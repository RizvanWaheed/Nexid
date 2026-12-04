using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Oidc.Application.Contracts;
using Nexid.Protocol.Oidc.Domain;
using Nexid.Auth.SharedKernel;

namespace Nexid.Protocol.Oidc.Application.Services;

/// <summary>
/// OpenID Connect authorization endpoint use case. Resolves the client's tenant, checks the session against prompt/max_age,
/// and asks the App Registry's policy decision point for login method, MFA, assignment and claim release.
/// </summary>
public sealed class AuthorizeInteractorServices(IAppRegistryClientClientContracts apps, ISessionClientClientContracts sessions, ITenantDirectoryTenancy tenants, ITenantContextTenancy tenantContext,
    IAuditPublisherAuditing audit, TimeProvider time)
{
    public const string AccessDenied = "access_denied";
    public const string LoginRequired = "login_required";
    public const string InteractionRequired = "interaction_required";

    public async Task<AuthorizeResultContracts> AuthorizeAsync(AuthorizeCommandContracts cmd, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(cmd.ClientId)) return AuthorizeResultContracts.Denied(AccessDenied, "Unknown client.");
        var app = await apps.GetByProtocolKeyAsync(AppProtocolDomain.Oidc, cmd.ClientId, ct);
        if (app is not { Enabled: true }) return AuthorizeResultContracts.Denied(AccessDenied, "The application is not available.");
        var tenant = await tenants.GetByIdAsync(app.TenantId, ct);
        if (tenant is not { Status: TenantStatusDomain.Active }) return AuthorizeResultContracts.Denied(AccessDenied, "The organisation is not available.");
        tenantContext.Set(tenant); // ambient tenant for the App Registry / Session calls below

        var session = cmd.Session;
        var signedIn = session is not null && session.TenantId == tenant.Id && !session.ActingOnChildTenant;
        var stale = signedIn && AuthenticationFreshness.IsExceeded(session!.AuthTime, cmd.MaxAge, time.GetUtcNow());
        if (!signedIn || cmd.PromptLogin || stale)
            return cmd.PromptNone
                ? AuthorizeResultContracts.Denied(LoginRequired, "The user is not signed in.", tenant, app)
                : new AuthorizeResultContracts(signedIn || cmd.PromptLogin ? AuthorizeVerdict.ForcedLogin : AuthorizeVerdict.Login, tenant, app, null);

        var decision = await apps.DecideAsync(app.Id, new AppPolicyRequestContracts(session!.UserId, session.Amr, cmd.Scopes, AcrPolicy.RequestMfa(cmd.AcrValues)), ct);
        switch (decision.Outcome)
        {
            case PolicyOutcomesContracts.Allow:
                return new AuthorizeResultContracts(AuthorizeVerdict.Issue, tenant, app, decision);
            case PolicyOutcomesContracts.LoginRequired:
                return cmd.PromptNone
                    ? AuthorizeResultContracts.Denied(LoginRequired, "Sign in with a method allowed for this application.", tenant, app)
                    : new AuthorizeResultContracts(AuthorizeVerdict.ForcedLogin, tenant, app, decision);
            case PolicyOutcomesContracts.MfaRequired:
                return cmd.PromptNone
                    ? AuthorizeResultContracts.Denied(InteractionRequired, "Multi-factor authentication is required.", tenant, app)
                    : new AuthorizeResultContracts(AuthorizeVerdict.Mfa, tenant, app, decision);
        }

        if (decision.Reason == "account_inactive" && session.SessionId is Guid sid)
        {
            await sessions.RevokeAsync(sid, "account_inactive", ct);
            return new AuthorizeResultContracts(AuthorizeVerdict.ForcedLogin, tenant, app, decision);
        }
        await audit.RecordAsync(new AuditEntryAuditing("oidc.authorize.denied", AuditOutcomeDomain.Failure)
        {
            TargetType = "application", TargetId = app.Id.ToString(), Data = new { reason = decision.Reason, clientId = cmd.ClientId },
        }, ct);
        return AuthorizeResultContracts.Denied(AccessDenied, decision.Reason == "not_assigned" ? "You are not assigned to this application." : "Access to this application is denied.",
            tenant, app);
    }
}
