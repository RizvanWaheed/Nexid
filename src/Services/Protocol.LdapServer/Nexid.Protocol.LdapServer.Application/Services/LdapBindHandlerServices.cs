using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.LdapServer.Application.Abstractions;
using Nexid.Protocol.LdapServer.Application.Contracts;
using Nexid.Protocol.LdapServer.Domain;
using Nexid.Auth.SharedKernel;

namespace Nexid.Protocol.LdapServer.Application.Services;

/// <summary>
/// Simple bind (RFC 4513 §5.1). Service accounts authenticate with their secret; users with their Nexid password via the
/// Password service, then the application's policy (assignment, login methods, MFA) is enforced by the App Registry.
/// When MFA is required the 6-digit TOTP code is appended to the password ("secret123456").
/// </summary>
public sealed class LdapBindHandlerServices(ILdapServerDbContextAbstractions db, ISecretHasherAbstractions hasher, ITenantDirectoryTenancy tenants, ITenantContextTenancy tenantContext, IPasswordClientClientContracts passwords,
    ITotpClientClientContracts totp, IAppRegistryClientClientContracts apps, IDirectoryClientClientContracts directory, LdapDit dit, LdapServerSettingsContracts settings, IAuditPublisherAuditing audit, TimeProvider time)
{
    private static readonly IReadOnlyList<string> Scopes = ["openid", "profile", "email", "roles", "groups"];
    private static readonly LdapOperationResultContracts Invalid = LdapOperationResultContracts.Error(LdapResultCode.InvalidCredentials, "Invalid credentials.");

    public async Task<LdapOperationResultContracts> BindAsync(LdapConnectionStateContracts state, LdapBindRequestContracts request, CancellationToken ct)
    {
        state.Reset();
        if (request.Version != 3) return LdapOperationResultContracts.Error(LdapResultCode.ProtocolError, "Only LDAPv3 is supported.");
        if (request.SaslMechanism is not null) return LdapOperationResultContracts.Error(LdapResultCode.AuthMethodNotSupported, "SASL is not supported; use a simple bind.");
        if (string.IsNullOrEmpty(request.Name) && string.IsNullOrEmpty(request.Password)) return LdapOperationResultContracts.Success; // anonymous
        // RFC 4513 §5.1.2: an empty password with a name is an unauthenticated bind; refuse it rather than appear "logged in".
        if (string.IsNullOrEmpty(request.Password)) return LdapOperationResultContracts.Error(LdapResultCode.UnwillingToPerform, "Unauthenticated binds are not allowed.");
        if (!state.IsSecure && settings.RequireSecureBind)
            return LdapOperationResultContracts.Error(LdapResultCode.ConfidentialityRequired, "Use LDAPS or StartTLS before binding.");
        if (!DistinguishedName.TryParse(request.Name, out var dn)) return LdapOperationResultContracts.Error(LdapResultCode.InvalidDnSyntax, "Invalid bind DN.");

        var location = dit.Locate(dn);
        if (location.Kind is not (DitNodeKind.User or DitNodeKind.ServiceAccount)) return await FailAsync(state, dn, "unknown_dn", ct);
        var tenant = await tenants.GetBySlugAsync(location.Tenant!, ct);
        if (tenant is not { Status: TenantStatusDomain.Active }) return await FailAsync(state, dn, "unknown_tenant", ct);
        tenantContext.Set(tenant);
        var org = location.Organization!.ToLowerInvariant();
        var config = await db.Applications.AsNoTracking().FirstOrDefaultAsync(a => a.Organization == org, ct);
        if (config is null) return await FailAsync(state, dn, "unknown_application", ct);
        var app = await apps.GetAsync(config.ApplicationId, ct);
        if (app is not { Enabled: true }) return await FailAsync(state, dn, "application_disabled", ct);

        return location.Kind == DitNodeKind.ServiceAccount
            ? await ServiceAccountAsync(state, tenant, config, dn, location.Leaf!, request.Password, ct)
            : await UserAsync(state, tenant, config, app, dn, location.Leaf!, request.Password, ct);
    }

    private async Task<LdapOperationResultContracts> ServiceAccountAsync(LdapConnectionStateContracts state, TenantInfoTenancy tenant, LdapApplicationConfig config, DistinguishedName dn,
        string name, string secret, CancellationToken ct)
    {
        var normalized = name.Trim().ToLowerInvariant();
        var account = await db.ServiceAccounts.FirstOrDefaultAsync(a => a.ApplicationId == config.ApplicationId && a.Name == normalized && a.Enabled, ct);
        if (account is null || !hasher.Verify(secret, account.SecretHash)) return await FailAsync(state, dn, "invalid_secret", ct);

        var now = time.GetUtcNow();
        if (account.LastUsedAt is null || account.LastUsedAt < now.AddMinutes(-5))
        {
            account.LastUsedAt = now; // throttled: applications bind constantly
            await db.SaveChangesAsync(ct);
        }
        state.Authenticate(LdapIdentityKindContracts.ServiceAccount, tenant.Id, tenant.Slug, config.ApplicationId, config.Organization, dn, null);
        return LdapOperationResultContracts.Success;
    }

    private async Task<LdapOperationResultContracts> UserAsync(LdapConnectionStateContracts state, TenantInfoTenancy tenant, LdapApplicationConfig config, ApplicationInfoDtoContracts app,
        DistinguishedName dn, string uid, string password, CancellationToken ct)
    {
        var user = await directory.LookupAsync(uid, ct);
        if (user is null || !string.Equals(user.UserName, uid, StringComparison.OrdinalIgnoreCase)) return await FailAsync(state, dn, "unknown_user", ct);

        // Policy pre-check: decides whether a TOTP code must be split from the password, and rejects unassigned users
        // before their password is tried (no lockout from applications they cannot use).
        var pre = await apps.DecideAsync(app.Id, new AppPolicyRequestContracts(user.Id, ["pwd"], Scopes, false), ct);
        if (pre.Outcome is not (PolicyOutcomesContracts.Allow or PolicyOutcomesContracts.MfaRequired)) return await FailAsync(state, dn, pre.Reason ?? "denied", ct, user.Id);

        string? code = null;
        if (pre.Outcome == PolicyOutcomesContracts.MfaRequired)
        {
            if (password.Length <= 6 || !password[^6..].All(char.IsAsciiDigit) || !await totp.IsEnabledAsync(user.Id, ct))
                return await FailAsync(state, dn, "mfa_required", ct, user.Id, "Multi-factor authentication required: append your 6-digit code to the password.");
            code = password[^6..];
            password = password[..^6];
        }

        var check = await passwords.CheckCredentialsAsync(new CredentialCheckRequestContracts(user.UserName, password), ct);
        if (!check.Ok || check.UserId != user.Id)
            return await FailAsync(state, dn, check.Outcome, ct, user.Id, check.Outcome == "locked" ? "The account is temporarily locked." : null);

        var amr = check.Amr.ToList();
        if (code is not null)
        {
            if (!await totp.VerifyAsync(user.Id, code, ct)) return await FailAsync(state, dn, "invalid_totp", ct, user.Id);
            amr.AddRange(["otp", "mfa"]);
        }
        var decision = await apps.DecideAsync(app.Id, new AppPolicyRequestContracts(user.Id, amr, Scopes, false), ct);
        if (!decision.IsAllowed) return await FailAsync(state, dn, decision.Reason ?? decision.Outcome, ct, user.Id);

        state.Authenticate(LdapIdentityKindContracts.User, tenant.Id, tenant.Slug, config.ApplicationId, config.Organization, dit.User(tenant.Slug, config.Organization, user.UserName),
            user.Id);
        await audit.RecordAsync(new AuditEntryAuditing("user.login.succeeded")
        {
            ActorType = "user", ActorId = user.Id.ToString(), TargetType = "application", TargetId = app.Id.ToString(),
            Data = new { method = "ldap_bind", amr, remote = state.RemoteAddress },
        }, ct);
        return LdapOperationResultContracts.Success;
    }

    private async Task<LdapOperationResultContracts> FailAsync(LdapConnectionStateContracts state, DistinguishedName dn, string reason, CancellationToken ct, Guid? userId = null,
        string? message = null)
    {
        state.FailedBinds++;
        if (tenantContext.TenantId is not null)
            await audit.RecordAsync(new AuditEntryAuditing("ldap.bind.failed", AuditOutcomeDomain.Failure)
            {
                TargetType = userId is null ? "ldap_dn" : "user", TargetId = userId?.ToString() ?? dn.ToString(), Data = new { reason, remote = state.RemoteAddress },
            }, ct);
        return message is null ? Invalid : LdapOperationResultContracts.Error(LdapResultCode.InvalidCredentials, message);
    }
}
