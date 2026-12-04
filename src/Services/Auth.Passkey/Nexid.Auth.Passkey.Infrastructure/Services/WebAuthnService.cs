using System.Text.Json;
using Fido2NetLib;
using Fido2NetLib.Objects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Nexid.Auth.Auditing;
using Nexid.Auth.Contracts;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Passkey.Application.Services;
using Nexid.Auth.Passkey.Domain;
using Nexid.Auth.Passkey.Infrastructure.Persistence;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Passkey.Infrastructure.Services;

/// <summary>FIDO2 ceremonies: security keys, Touch ID / Face ID, Windows Hello and synced passkeys.</summary>
public sealed class WebAuthnService(IFido2 fido2, PasskeyDbContextPersistence db, IDistributedCache cache, IEventPublisherMessaging events, IAuditPublisherAuditing audit, TimeProvider time)
{
    public const string Method = PasskeyCredentialService.Method;
    private static readonly DistributedCacheEntryOptions FlowTtl = new() { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5) };

    public async Task<(string FlowId, CredentialCreateOptions Options)> BeginRegistrationAsync(UserDtoContracts user, CancellationToken ct)
    {
        var existing = await db.Credentials.AsNoTracking().Where(c => c.UserId == user.Id).Select(c => new { c.CredentialId, c.Transports }).ToListAsync(ct);
        var options = fido2.RequestNewCredential(new RequestNewCredentialParams
        {
            User = new Fido2User { Id = user.Id.ToByteArray(), Name = user.UserName, DisplayName = user.DisplayName },
            ExcludeCredentials = existing.Select(c => Descriptor(c.CredentialId, c.Transports)).ToList(),
            AuthenticatorSelection = new AuthenticatorSelection
            {
                ResidentKey = ResidentKeyRequirement.Preferred,
                UserVerification = UserVerificationRequirement.Preferred,
            },
            AttestationPreference = AttestationConveyancePreference.None,
            Extensions = new AuthenticationExtensionsClientInputs { CredProps = true },
        });
        var flowId = Guid.NewGuid().ToString("N");
        await cache.SetStringAsync(Key("reg", flowId), JsonSerializer.Serialize(new RegistrationFlowServices(options.ToJson(), user.Id)), FlowTtl, ct);
        return (flowId, options);
    }

    public async Task<WebAuthnCredential> CompleteRegistrationAsync(UserDtoContracts user, string flowId, AuthenticatorAttestationRawResponse response, string? nickname, CancellationToken ct)
    {
        var raw = await cache.GetStringAsync(Key("reg", flowId), ct) ?? throw new DomainValidationExceptionDomain("The security-key registration expired. Start again.");
        await cache.RemoveAsync(Key("reg", flowId), ct);
        var flow = JsonSerializer.Deserialize<RegistrationFlowServices>(raw)!;
        if (flow.UserId != user.Id) throw new ForbiddenExceptionDomain("Registration ceremony belongs to another user.");

        var registered = await fido2.MakeNewCredentialAsync(new MakeNewCredentialParams
        {
            AttestationResponse = response,
            OriginalOptions = CredentialCreateOptions.FromJson(flow.OptionsJson),
            IsCredentialIdUniqueToUserCallback = async (args, token) =>
                !await db.Credentials.IgnoreQueryFilters().AnyAsync(c => c.CredentialId == args.CredentialId, token),
        }, ct);

        var first = !await db.Credentials.AnyAsync(c => c.UserId == user.Id, ct);
        var name = nickname?.Trim();
        var credential = new WebAuthnCredential
        {
            TenantId = user.TenantId,
            UserId = user.Id,
            CredentialId = registered.Id,
            PublicKey = registered.PublicKey,
            UserHandle = registered.User.Id,
            SignCount = registered.SignCount,
            AaGuid = registered.AaGuid,
            AttestationFormat = registered.AttestationFormat,
            Transports = registered.Transports?.Select(t => t.ToString()).ToList() ?? [],
            IsBackupEligible = registered.IsBackupEligible,
            IsBackedUp = registered.IsBackedUp,
            Nickname = string.IsNullOrWhiteSpace(name) ? DefaultNickname(registered) : name[..Math.Min(64, name.Length)],
            CreatedAt = time.GetUtcNow(),
        };
        db.Credentials.Add(credential);
        if (first) events.Enqueue(new FactorEnrolledEvents(user.Id, Method) { TenantId = user.TenantId });
        audit.Enqueue(new AuditEntryAuditing("user.mfa.enrolled")
        {
            TargetType = "user", TargetId = user.Id.ToString(), Data = new { method = Method, credential.Nickname, credential.AaGuid },
        });
        await db.SaveChangesAsync(ct);
        return credential;
    }

    /// <param name="userId">Known user (second factor / username-first) or null for usernameless sign-in.</param>
    /// <param name="requireUserVerification">Passwordless sign-in requires UV (PIN/biometric) so the key alone is multi-factor.</param>
    public async Task<(string FlowId, AssertionOptions Options)> BeginAssertionAsync(Guid? userId, Guid tenantId, Guid? pendingId, bool requireUserVerification, CancellationToken ct)
    {
        var allowed = new List<PublicKeyCredentialDescriptor>();
        if (userId is Guid uid)
        {
            var creds = await db.Credentials.AsNoTracking().Where(c => c.UserId == uid).Select(c => new { c.CredentialId, c.Transports }).ToListAsync(ct);
            allowed.AddRange(creds.Select(c => Descriptor(c.CredentialId, c.Transports)));
        }

        var options = fido2.GetAssertionOptions(new GetAssertionOptionsParams
        {
            AllowedCredentials = allowed,
            UserVerification = requireUserVerification ? UserVerificationRequirement.Required : UserVerificationRequirement.Preferred,
            Extensions = new AuthenticationExtensionsClientInputs(),
        });
        var flowId = Guid.NewGuid().ToString("N");
        await cache.SetStringAsync(Key("auth", flowId), JsonSerializer.Serialize(new AssertionFlowServices(options.ToJson(), userId, tenantId, pendingId)), FlowTtl, ct);
        return (flowId, options);
    }

    /// <returns>The verified flow and the owner of the credential.</returns>
    public async Task<(AssertionFlowServices Flow, Guid UserId)> CompleteAssertionAsync(string flowId, AuthenticatorAssertionRawResponse response, CancellationToken ct)
    {
        var raw = await cache.GetStringAsync(Key("auth", flowId), ct) ?? throw new DomainValidationExceptionDomain("The security-key challenge expired. Try again.");
        await cache.RemoveAsync(Key("auth", flowId), ct);
        var flow = JsonSerializer.Deserialize<AssertionFlowServices>(raw)!;

        var credential = await db.Credentials.IgnoreQueryFilters()
                             .FirstOrDefaultAsync(c => c.TenantId == flow.TenantId && c.CredentialId == response.RawId, ct)
                         ?? throw new DomainValidationExceptionDomain("This security key is not registered.");
        if (flow.UserId is Guid expected && credential.UserId != expected)
            throw new DomainValidationExceptionDomain("This security key belongs to a different account.");

        var result = await fido2.MakeAssertionAsync(new MakeAssertionParams
        {
            AssertionResponse = response,
            OriginalOptions = AssertionOptions.FromJson(flow.OptionsJson),
            StoredPublicKey = credential.PublicKey,
            StoredSignatureCounter = credential.SignCount,
            IsUserHandleOwnerOfCredentialIdCallback = (args, _) =>
                Task.FromResult(args.UserHandle is null || args.UserHandle.AsSpan().SequenceEqual(credential.UserHandle)),
        }, ct);

        credential.SignCount = result.SignCount;
        credential.IsBackedUp = result.IsBackedUp;
        credential.LastUsedAt = time.GetUtcNow();
        await db.SaveChangesAsync(ct);
        return (flow, credential.UserId);
    }

    private static PublicKeyCredentialDescriptor Descriptor(byte[] id, IEnumerable<string> transports)
    {
        var parsed = transports
            .Select(t => Enum.TryParse<AuthenticatorTransport>(t, true, out var v) ? v : (AuthenticatorTransport?)null)
            .Where(t => t is not null).Select(t => t!.Value).ToArray();
        return new PublicKeyCredentialDescriptor(PublicKeyCredentialType.PublicKey, id, parsed.Length == 0 ? null : parsed);
    }

    private static string DefaultNickname(RegisteredPublicKeyCredential c) =>
        c.IsBackupEligible ? "Passkey" : c.Transports?.Contains(AuthenticatorTransport.Internal) == true ? "Built-in authenticator" : "Security key";

    private static string Key(string kind, string flowId) => $"webauthn:{kind}:{flowId}";
}
