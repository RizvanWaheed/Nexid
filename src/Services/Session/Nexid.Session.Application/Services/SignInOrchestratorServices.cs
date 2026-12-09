using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Session.Application.Abstractions;
using Nexid.Session.Application.Contracts;
using Nexid.Session.Domain;
using Nexid.Common.SharedKernel;


namespace Nexid.Session.Application.Services;

/// <summary>
/// Turns factor assertions from the authentication-method services into sessions:
/// first factor → (pending second factor) → session; step-up upgrades an existing session in place.
/// </summary>
public sealed class SignInOrchestratorServices(
    ISessionDbContextAbstractions db,
    SessionManagerServices sessions,
    ISessionCookieAbstractions cookie,
    IAssertionIssuerSecurity assertions,
    IPendingTokenServiceSecurity pendingTokens,
    IDirectoryClientClientContracts directory,
    ITenantDirectoryTenancy tenants,
    ITenantContextTenancy tenantContext,
    ICurrentUserSecurity currentUser,
    IEventPublisherMessaging events,
    IAuditPublisherAuditing audit,
    IClientContextAbstractions client,
    TimeProvider time)
{
    public async Task<EstablishSessionResponseContracts> EstablishAsync(string assertionToken, bool rememberMe, CancellationToken ct)
    {
        var assertion = await assertions.ValidateAsync(assertionToken)
                        ?? throw new UnauthorizedExceptionDomain("The sign-in proof is invalid or expired.", "invalid_assertion");
        if (!AssertionPolicySecurity.IsAllowed(assertion))
            throw new ForbiddenExceptionDomain($"{assertion.Issuer} may not assert {string.Join(",", assertion.Amr)} at stage {assertion.Stage}.");
        if (tenantContext.TenantId is Guid requestTenant && requestTenant != assertion.TenantId)
            throw new ForbiddenExceptionDomain("The sign-in belongs to a different organisation.");
        if (tenantContext.Tenant is null)
            tenantContext.Set(await tenants.GetByIdAsync(assertion.TenantId, ct) ?? throw new NotFoundExceptionDomain("Tenant"));

        await ConsumeAsync(assertion, ct);

        var user = await directory.GetUserAsync(assertion.UserId, ct) ?? throw new UnauthorizedExceptionDomain("Unknown account.");
        if (user.Status != UserStatusDomain.Active) throw new ForbiddenExceptionDomain("This account is not active.");

        switch (assertion.Stage)
        {
            case AssertionStageSecurity.First:
            {
                // A biometric first factor is never followed by another biometric: the second factor must be of another kind.
                var methods = await GetMethodsAsync(user.Id, assertion.Amr, ct);
                if (methods.Count == 0) return await CreateSessionAsync(user, assertion.Amr, rememberMe, ct);
                var pending = await CreatePendingAsync(user.Id, assertion.Amr, rememberMe, null, ct);
                await audit.RecordAsync(new AuditEntryAuditing("user.login.first_factor")
                {
                    ActorType = "user", ActorId = user.Id.ToString(), TargetType = "user", TargetId = user.Id.ToString(), Data = new { amr = assertion.Amr },
                }, ct);
                return EstablishSessionResponseContracts.MfaRequired(pendingTokens.Issue(pending.Id, user.Id, user.TenantId), methods);
            }

            case AssertionStageSecurity.Complete:
                return await CreateSessionAsync(user, assertion.Amr, rememberMe, ct);

            case AssertionStageSecurity.Second:
            {
                var pending = await db.PendingLogins.FirstOrDefaultAsync(p => p.Id == assertion.PendingId, ct);
                if (pending is null || pending.UserId != user.Id || pending.ExpiresAt < time.GetUtcNow())
                    throw new UnauthorizedExceptionDomain("The sign-in attempt expired. Start again.", "pending_expired");
                db.PendingLogins.Remove(pending);
                await db.SaveChangesAsync(ct);

                var amr = pending.AuthMethods.Concat(assertion.Amr).Append("mfa").Distinct(StringComparer.Ordinal).ToList();
                if (pending.StepUpSessionId is Guid sid)
                {
                    var (upgraded, token) = await sessions.AddAuthMethodsAsync(sid, amr, ct);
                    cookie.Write(token, upgraded.Persistent ? upgraded.ExpiresAt : null);
                    await audit.RecordAsync(new AuditEntryAuditing("user.mfa.step_up")
                    {
                        ActorType = "user", ActorId = user.Id.ToString(), TargetType = "session", TargetId = sid.ToString(), Data = new { amr },
                    }, ct);
                    return EstablishSessionResponseContracts.Ok();
                }
                return await CreateSessionAsync(user, amr, pending.Remember, ct);
            }

            default:
                throw new DomainValidationExceptionDomain("Unsupported assertion stage.");
        }
    }

    /// <summary>Starts a step-up for the current session (app requires MFA, or a sensitive self-service action).</summary>
    public async Task<StepUpResponseContracts> BeginStepUpAsync(CancellationToken ct)
    {
        var userId = currentUser.UserId;
        var sessionId = currentUser.SessionId ?? throw new UnauthorizedExceptionDomain("No active session.");
        var pending = await CreatePendingAsync(userId, currentUser.Amr, false, sessionId, ct);
        return new StepUpResponseContracts(pendingTokens.Issue(pending.Id, userId, currentUser.TenantId!.Value), await GetMethodsAsync(userId, currentUser.Amr, ct), currentUser.HasMfa);
    }

    public async Task<PendingStatusResponseContracts> GetPendingAsync(string pendingToken, CancellationToken ct)
    {
        var pending = await pendingTokens.RequireAsync(pendingToken, tenantContext.TenantId);
        var user = await directory.GetUserAsync(pending.UserId, ct) ?? throw new NotFoundExceptionDomain("User");
        var first = await db.PendingLogins.Where(p => p.Id == pending.PendingId).Select(p => p.AuthMethods).FirstOrDefaultAsync(ct) ?? [];
        return new PendingStatusResponseContracts(await GetMethodsAsync(user.Id, first, ct), user.DisplayName, user.Email);
    }

    public async Task SignOutAsync(CancellationToken ct)
    {
        var token = cookie.Read();
        if (token is not null && await sessions.RevokeByTokenAsync(token, "logout", ct) > 0 && currentUser.UserIdOrNull is Guid uid)
            await audit.RecordAsync(new AuditEntryAuditing("user.logout") { TargetType = "user", TargetId = uid.ToString(), Data = new { sessionId = currentUser.SessionId } }, ct);
        cookie.Clear();
    }

    private async Task<EstablishSessionResponseContracts> CreateSessionAsync(UserDtoContracts user, IReadOnlyCollection<string> amr, bool remember, CancellationToken ct)
    {
        var (session, token) = await sessions.CreateAsync(user, amr, remember, client.IpAddress, client.UserAgent, ct);
        cookie.Write(token, remember ? session.ExpiresAt : null);

        events.Enqueue(new UserSignedInEvents(user.Id, session.Id, session.AuthMethods) { TenantId = user.TenantId });
        audit.Enqueue(new AuditEntryAuditing("user.login.succeeded")
        {
            TenantId = user.TenantId, ActorType = "user", ActorId = user.Id.ToString(), ActorDisplay = user.UserName,
            TargetType = "user", TargetId = user.Id.ToString(),
            Data = new { amr = session.AuthMethods, sessionId = session.Id, device = session.DeviceLabel },
        });
        await db.SaveChangesAsync(ct);
        return EstablishSessionResponseContracts.Ok();
    }

    private async Task<PendingLogin> CreatePendingAsync(Guid userId, IEnumerable<string> amr, bool remember, Guid? stepUpSessionId, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var pending = new PendingLogin
        {
            UserId = userId,
            AuthMethods = amr.ToList(),
            Remember = remember,
            StepUpSessionId = stepUpSessionId,
            CreatedAt = now,
            ExpiresAt = now.Add(TokenIssuersSecurity.PendingLifetime),
        };
        db.PendingLogins.Add(pending);
        await db.SaveChangesAsync(ct);
        return pending;
    }

    private async Task<IReadOnlyList<string>> GetMethodsAsync(Guid userId, IReadOnlyCollection<string> firstFactorAmr, CancellationToken ct)
    {
        var factors = await db.UserFactors.Where(f => f.UserId == userId).Select(f => f.Method).ToListAsync(ct);
        return SecondFactorMethodsServices.From(factors, firstFactorAmr, tenantContext.Require().SignInMethods);
    }

    private async Task ConsumeAsync(FactorAssertionSecurity assertion, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(assertion.TokenId)) throw new UnauthorizedExceptionDomain("The sign-in proof is invalid.", "invalid_assertion");
        db.ConsumedAssertions.Add(new ConsumedAssertion { TokenId = assertion.TokenId, ExpiresAt = assertion.ExpiresAt });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new UnauthorizedExceptionDomain("The sign-in proof was already used.", "assertion_replayed");
        }
    }
}
