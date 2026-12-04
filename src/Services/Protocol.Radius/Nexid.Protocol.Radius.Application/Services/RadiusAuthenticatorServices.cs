using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Radius.Application.Contracts;
using Nexid.Protocol.Radius.Domain;
using Nexid.Auth.SharedKernel;

namespace Nexid.Protocol.Radius.Application.Services;

/// <summary>
/// PAP authentication against Nexid: password via the Password service, the application's policy via the App Registry and,
/// when MFA is required, a TOTP code by Access-Challenge (state kept in the distributed cache so any replica can answer) or
/// appended to the password.
/// </summary>
public sealed class RadiusAuthenticatorServices(ITenantDirectoryTenancy tenants, ITenantContextTenancy tenantContext, IAppRegistryClientClientContracts apps, IDirectoryClientClientContracts directory,
    IPasswordClientClientContracts passwords, ITotpClientClientContracts totp, IDistributedCache cache, IAuditPublisherAuditing audit)
{
    private static readonly IReadOnlyList<string> Scopes = ["openid", "profile", "email", "roles", "groups"];
    private static readonly TimeSpan ChallengeLifetime = TimeSpan.FromMinutes(2);
    private const int MaxCodeAttempts = 3;

    private sealed record PendingChallenge(Guid UserId, List<string> Amr, int Attempts);

    public async Task<RadiusDecisionContracts> AuthenticateAsync(RadiusClientInfoContracts client, RadiusAccessRequestContracts request, CancellationToken ct)
    {
        var tenant = await tenants.GetByIdAsync(client.TenantId, ct);
        if (tenant is not { Status: TenantStatusDomain.Active }) return RadiusDecisionContracts.Reject();
        tenantContext.Set(tenant);
        var app = await apps.GetAsync(client.ApplicationId, ct);
        if (app is not { Enabled: true }) return RadiusDecisionContracts.Reject();

        if (request.State is { Length: > 0 } state) return await AnswerChallengeAsync(client, app, request, state, ct);

        var user = await directory.LookupAsync(request.UserName, ct);
        if (user is null) return await FailAsync(client, request, null, "unknown_user", ct);
        var pre = await apps.DecideAsync(app.Id, new AppPolicyRequestContracts(user.Id, ["pwd"], Scopes, false), ct);
        if (pre.Outcome is not (PolicyOutcomesContracts.Allow or PolicyOutcomesContracts.MfaRequired)) return await FailAsync(client, request, user.Id, pre.Reason ?? "denied", ct);

        var password = request.Password;
        string? code = null;
        if (pre.Outcome == PolicyOutcomesContracts.MfaRequired && client.MfaMode == RadiusMfaMode.AppendedCode)
        {
            if (password.Length <= 6 || !password[^6..].All(char.IsAsciiDigit))
                return await FailAsync(client, request, user.Id, "mfa_code_missing", ct, "Append your 6-digit authenticator code to the password.");
            code = password[^6..];
            password = password[..^6];
        }

        var check = await passwords.CheckCredentialsAsync(new CredentialCheckRequestContracts(user.UserName, password), ct);
        if (!check.Ok || check.UserId != user.Id) return await FailAsync(client, request, user.Id, check.Outcome, ct);
        var amr = check.Amr.ToList();

        if (code is not null)
        {
            if (!await totp.VerifyAsync(user.Id, code, ct)) return await FailAsync(client, request, user.Id, "invalid_totp", ct);
            amr.AddRange(["otp", "mfa"]);
        }
        else if (pre.Outcome == PolicyOutcomesContracts.MfaRequired)
        {
            if (!await totp.IsEnabledAsync(user.Id, ct))
                return await FailAsync(client, request, user.Id, "mfa_not_enrolled", ct, "Set up an authenticator app in your Nexid account first.");
            var token = RandomNumberGenerator.GetBytes(16);
            await cache.SetStringAsync(Key(client, token), JsonSerializer.Serialize(new PendingChallenge(user.Id, amr, 0)),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ChallengeLifetime }, ct);
            return new RadiusDecisionContracts(RadiusDecisionKindContracts.Challenge, "Enter the 6-digit code from your authenticator app", token);
        }

        return await FinalAsync(client, app, request, user.Id, amr, ct);
    }

    private async Task<RadiusDecisionContracts> AnswerChallengeAsync(RadiusClientInfoContracts client, ApplicationInfoDtoContracts app, RadiusAccessRequestContracts request, byte[] state, CancellationToken ct)
    {
        var key = Key(client, state);
        var json = await cache.GetStringAsync(key, ct);
        if (json is null) return RadiusDecisionContracts.Reject("The sign-in has expired; try again.");
        var pending = JsonSerializer.Deserialize<PendingChallenge>(json)!;
        var code = request.Password.Trim();
        if (code.Length != 6 || !code.All(char.IsAsciiDigit) || !await totp.VerifyAsync(pending.UserId, code, ct))
        {
            if (pending.Attempts + 1 >= MaxCodeAttempts)
            {
                await cache.RemoveAsync(key, ct);
                return await FailAsync(client, request, pending.UserId, "invalid_totp", ct);
            }
            await cache.SetStringAsync(key, JsonSerializer.Serialize(pending with { Attempts = pending.Attempts + 1 }),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ChallengeLifetime }, ct);
            return new RadiusDecisionContracts(RadiusDecisionKindContracts.Challenge, "Invalid code. Enter the 6-digit code from your authenticator app", state);
        }
        await cache.RemoveAsync(key, ct); // one use
        return await FinalAsync(client, app, request, pending.UserId, [.. pending.Amr, "otp", "mfa"], ct);
    }

    private async Task<RadiusDecisionContracts> FinalAsync(RadiusClientInfoContracts client, ApplicationInfoDtoContracts app, RadiusAccessRequestContracts request, Guid userId, List<string> amr,
        CancellationToken ct)
    {
        var decision = await apps.DecideAsync(app.Id, new AppPolicyRequestContracts(userId, amr, Scopes, false), ct);
        if (!decision.IsAllowed) return await FailAsync(client, request, userId, decision.Reason ?? decision.Outcome, ct);
        await audit.RecordAsync(new AuditEntryAuditing("user.login.succeeded")
        {
            ActorType = "user", ActorId = userId.ToString(), TargetType = "application", TargetId = app.Id.ToString(),
            Data = new { method = "radius", nas = client.Name, request.NasIdentifier, request.CallingStationId, amr },
        }, ct);
        return new RadiusDecisionContracts(RadiusDecisionKindContracts.Accept, null, null, client.SendRolesAsFilterId ? decision.Roles : [], $"nexid:{userId:N}");
    }

    private async Task<RadiusDecisionContracts> FailAsync(RadiusClientInfoContracts client, RadiusAccessRequestContracts request, Guid? userId, string reason, CancellationToken ct,
        string? message = null)
    {
        await audit.RecordAsync(new AuditEntryAuditing("user.login.failed", AuditOutcomeDomain.Failure)
        {
            TargetType = userId is null ? "radius_user" : "user", TargetId = userId?.ToString() ?? request.UserName,
            Data = new { method = "radius", nas = client.Name, reason, request.CallingStationId, remote = request.RemoteAddress },
        }, ct);
        return RadiusDecisionContracts.Reject(message);
    }

    private static string Key(RadiusClientInfoContracts client, byte[] state) => $"radius:challenge:{client.Id:N}:{Convert.ToHexString(state)}";
}
