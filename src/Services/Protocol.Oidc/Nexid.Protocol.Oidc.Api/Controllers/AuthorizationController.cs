using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Oidc.Application.Contracts;
using Nexid.Protocol.Oidc.Application.Services;
using Nexid.Protocol.Oidc.Domain;
using Nexid.Protocols.OpenIddict;
using Nexid.Protocols.OpenIddict.Audiences;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Nexid.Protocol.Oidc.Api.Controllers;

/// <summary>
/// OpenID Connect provider endpoints (authorize, userinfo, end-session). This controller only translates between OpenIddict
/// and the use cases; discovery and JWKS are produced by OpenIddict. Tokens are redeemed at the OAuth 2.0 service.
/// </summary>
[ApiExplorerSettings(IgnoreApi = true)]
[Authorize(Policy = PoliciesSecurity.Edge)]
public sealed class AuthorizationController(
    AuthorizeInteractorServices authorize,
    UserInfoInteractorServices userInfo,
    IOpenIddictApplicationManager applicationManager,
    IOpenIddictAuthorizationManager authorizationManager,
    IOpenIddictScopeManager scopeManager,
    ICurrentUserSecurity me,
    ISessionClientClientContracts sessions,
    IAuditPublisherAuditing audit,
    IOptions<NexidOptions> options,
    IHostEnvironment env,
    TimeProvider time) : Controller
{
    [HttpGet("~/connect/authorize"), HttpPost("~/connect/authorize"), IgnoreAntiforgeryToken]
    public async Task<IActionResult> Authorize(CancellationToken ct)
    {
        var request = HttpContext.GetOpenIddictServerRequest() ?? throw new InvalidOperationException("The OpenID Connect request cannot be retrieved.");
        var session = me.IsUser ? new SessionFactsContracts(me.UserId, me.TenantId, me.IsActingOnChildTenant, me.SessionId, me.Amr, me.AuthTime) : null;
        var result = await authorize.AuthorizeAsync(new AuthorizeCommandContracts(request.ClientId, request.GetScopes(), request.HasPromptValue(PromptValues.Login),
            request.HasPromptValue(PromptValues.None), request.MaxAge, request.AcrValues, session), ct);

        switch (result.Verdict)
        {
            case AuthorizeVerdict.Deny:
                return Deny(result.Error!, result.ErrorDescription!);
            case AuthorizeVerdict.Login or AuthorizeVerdict.ForcedLogin:
                if (result.Decision?.Reason == "account_inactive") ClearSessionCookie();
                return RedirectToUi("/login", result.Tenant!.Slug, result.Verdict == AuthorizeVerdict.ForcedLogin);
            case AuthorizeVerdict.Mfa:
                return RedirectToUi("/login/mfa", result.Tenant!.Slug, false);
        }

        var decision = result.Decision!;
        var scopes = request.GetScopes();
        // RFC 8707: resources named here (validated by ValidateResourceHandlerAudiences) become the grant's audiences; each
        // token request then binds its access token to one of them. Without them, audiences come from the scopes.
        var named = request.GetResources().Select(ResourceGrantAudiences.Normalize).OfType<string>().Distinct(StringComparer.Ordinal).ToList();
        var resources = named.Count > 0 ? named : await TokenPrincipalFactory.ResourcesAsync(scopeManager, scopes, ct);
        var principal = TokenPrincipalFactory.Create(decision, scopes, resources, me.SessionId?.ToString(), me.Amr, me.AuthTime ?? time.GetUtcNow(),
            grantedResources: named, grantedScopes: scopes);

        var client = await applicationManager.FindByClientIdAsync(request.ClientId!, ct) ?? throw new InvalidOperationException("Client vanished.");
        var clientStoreId = await applicationManager.GetIdAsync(client, ct);
        var subject = decision.User!.Id.ToString();
        object? authorization = null;
        await foreach (var existing in authorizationManager.FindAsync(subject, clientStoreId, Statuses.Valid, AuthorizationTypes.Permanent, principal.GetScopes(), ct))
            authorization = existing;

        // Third-party applications need the user's approval of the scopes they ask for. A stored grant covering every scope
        // counts (until the user revokes it under Account → Connected apps); prompt=consent asks again.
        if (result.Application!.RequireConsent && (authorization is null || request.HasPromptValue(PromptValues.Consent)))
        {
            if (string.Equals(Request.Query["nexid_consent"], "denied", StringComparison.Ordinal) || (Request.HasFormContentType && Request.Form["nexid_consent"] == "denied"))
                return Deny(Errors.AccessDenied, "The user did not allow the application to access the account.");
            if (request.HasPromptValue(PromptValues.None)) return Deny(Errors.ConsentRequired, "The user has not approved this application yet.");
            if (authorization is null || !string.Equals(Request.Query["nexid_consent"], "granted", StringComparison.Ordinal))
                return RedirectToUi("/consent", result.Tenant!.Slug, false);
        }
        authorization ??= await authorizationManager.CreateAsync(principal, subject, clientStoreId!, AuthorizationTypes.Permanent, principal.GetScopes(), ct);
        principal.SetAuthorizationId(await authorizationManager.GetIdAsync(authorization, ct));

        await audit.RecordAsync(new AuditEntryAuditing("oidc.authorize.succeeded")
        {
            TargetType = "application", TargetId = result.Application!.Id.ToString(), Data = new { request.ClientId, scopes, resources = named, amr = me.Amr },
        }, ct);
        return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    [Authorize(AuthenticationSchemes = OpenIddictServerAspNetCoreDefaults.AuthenticationScheme)]
    [HttpGet("~/connect/userinfo"), HttpPost("~/connect/userinfo"), IgnoreAntiforgeryToken, Produces("application/json")]
    public async Task<IActionResult> UserInfo(CancellationToken ct)
    {
        if (!Guid.TryParse(User.GetClaim("tenant_id"), out var tenantId) || !Guid.TryParse(User.GetClaim(Claims.Subject), out var userId))
            return InvalidToken("The token is not valid for this organisation.");
        var claims = await userInfo.GetAsync(userId, tenantId, User.GetPresenters().FirstOrDefault(), User.GetClaims("amr"), User.GetScopes(), ct);
        return claims is null ? InvalidToken("The account or application is no longer available.") : Ok(claims);
    }

    [HttpGet("~/connect/endsession"), HttpPost("~/connect/endsession"), IgnoreAntiforgeryToken]
    public async Task<IActionResult> EndSession(CancellationToken ct)
    {
        if (me.IsUser && me.SessionId is Guid sid)
        {
            await sessions.RevokeAsync(sid, "rp_logout", ct);
            await audit.RecordAsync(new AuditEntryAuditing("user.logout")
            {
                TargetType = "user", TargetId = me.UserId.ToString(), Data = new { sessionId = sid, initiatedBy = "relying_party" },
            }, ct);
        }
        ClearSessionCookie();
        return SignOut(authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
            properties: new AuthenticationProperties { RedirectUri = "/login?loggedOut=1" });
    }

    /// <summary>The cookie is owned by the Session service; expiring it here only spares the browser a dead credential.</summary>
    private void ClearSessionCookie() => Response.Cookies.Delete(options.Value.SessionCookieName, new CookieOptions
    {
        HttpOnly = true, Secure = Request.IsHttps || !env.IsDevelopment(), SameSite = SameSiteMode.Lax, Path = "/",
    });

    private IActionResult RedirectToUi(string page, string tenantSlug, bool force)
    {
        var parameters = (Request.HasFormContentType ? Request.Form.ToList() : Request.Query.ToList())
            .Where(p => p.Key is not (Parameters.Prompt or Parameters.MaxAge or "nexid_consent")).ToList();
        var returnUrl = Request.PathBase + Request.Path + QueryString.Create(parameters);
        var url = $"{page}?tenant={Uri.EscapeDataString(tenantSlug)}&returnUrl={Uri.EscapeDataString(returnUrl)}";
        return Redirect(force ? url + "&force=1" : url);
    }

    private ForbidResult Deny(string error, string description) =>
        Forbid(authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
            properties: new AuthenticationProperties(new Dictionary<string, string?>
            {
                [OpenIddictServerAspNetCoreConstants.Properties.Error] = error,
                [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = description,
            }));

    private ChallengeResult InvalidToken(string description) =>
        Challenge(authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
            properties: new AuthenticationProperties(new Dictionary<string, string?>
            {
                [OpenIddictServerAspNetCoreConstants.Properties.Error] = Errors.InvalidToken,
                [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = description,
            }));
}
