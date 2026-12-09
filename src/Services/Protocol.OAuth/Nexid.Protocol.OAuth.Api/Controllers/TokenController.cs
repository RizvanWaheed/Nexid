using System.Collections.Immutable;
using System.Security.Claims;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Nexid.Auth.Auditing;
using Nexid.Auth.Security;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;
using Nexid.Protocols.OpenIddict;
using Nexid.Protocols.OpenIddict.Audiences;
using Nexid.Protocols.OpenIddict.Authorization;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Nexid.Protocol.OAuth.Api.Controllers;

/// <summary>
/// OAuth 2.0 token endpoint (RFC 6749): authorization_code (from the OIDC service), refresh_token, client_credentials,
/// device_code (RFC 8628), token exchange (RFC 8693) and CIBA (urn:openid:params:grant-type:ciba). Introspection (RFC 7662) and revocation (RFC 7009) are served by OpenIddict without pass-through.
/// </summary>
[ApiExplorerSettings(IgnoreApi = true)]
[Authorize(Policy = PoliciesSecurity.Edge)]
public sealed class TokenController(GrantEvaluatorServices grants, IOpenIddictScopeManager scopeManager, IOpenIddictApplicationManager applications,
    TokenEntitlementsAuthorization entitlements, TokenExchangeService exchanges, ClientRegistrationService registrations, CibaService ciba,
    IAuditPublisherAuditing audit, TimeProvider time) : Controller
{
    [HttpPost("~/connect/token"), IgnoreAntiforgeryToken, Produces("application/json")]
    public async Task<IActionResult> Exchange(CancellationToken ct)
    {
        var request = HttpContext.GetOpenIddictServerRequest() ?? throw new InvalidOperationException("The OAuth request cannot be retrieved.");

        if (request.IsClientCredentialsGrantType())
        {
            if (await grants.EnterClientTenantAsync(request.ClientId, ct) is not { } client || !await grants.IsClientEnabledAsync(client.ApplicationId, ct))
                return Fail(Errors.InvalidClient, "The application is not available.");
            var identity = new ClaimsIdentity(TokenValidationParameters.DefaultAuthenticationType, Claims.Name, Claims.Role);
            identity.SetClaim(Claims.Subject, request.ClientId)
                .SetClaim("tenant", client.Tenant.Slug)
                .SetClaim("tenant_id", client.Tenant.Id.ToString());
            IReadOnlyCollection<string> scopes = request.GetScopes();
            var named = request.GetResources().ToList();
            if (named.Count > 0)
            {
                // RFC 8707: a token for one API, with only the scopes that API accepts.
                var selection = ResourceSelectionAudiences.Select(named, [], scopes,
                    await ValidateResourceHandlerAudiences.PermittedAsync(applications, request.ClientId, ct));
                if (selection.Error is not null) return Fail(selection.Error, selection.Description!);
                scopes = selection.Scopes;
                identity.SetScopes(scopes);
                identity.SetResources(selection.Resource!);
            }
            else
            {
                identity.SetScopes(scopes);
                identity.SetResources(await TokenPrincipalFactory.ResourcesAsync(scopeManager, scopes.ToImmutableArray(), ct));
            }
            identity.SetDestinations(_ => [Destinations.AccessToken]);
            var clientPrincipal = new ClaimsPrincipal(identity);
            await entitlements.ApplyAsync(clientPrincipal, client.Tenant.Id, $"client:{request.ClientId}", request.ClientId!, scopes.ToImmutableArray(), ct);
            await audit.RecordAsync(new AuditEntryAuditing("oauth.token.client_credentials")
            {
                TenantId = client.Tenant.Id, ActorType = "client", ActorId = request.ClientId, TargetType = "application", TargetId = client.ApplicationId.ToString(),
                Data = new { scopes, resources = clientPrincipal.GetResources(), authz = clientPrincipal.GetClaim(TokenEntitlementsAuthorization.Mode) },
            }, ct);
            return SignIn(clientPrincipal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        if (request.IsAuthorizationCodeGrantType() || request.IsRefreshTokenGrantType() || request.IsDeviceCodeGrantType())
        {
            var stored = (await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme)).Principal
                         ?? throw new InvalidOperationException("The grant principal cannot be retrieved.");
            if (!Guid.TryParse(stored.GetClaim(Claims.Subject), out var userId)) return Fail(Errors.InvalidGrant, "Unknown subject.");

            var amr = stored.GetClaims("amr");
            // The grant as authorized (an earlier access token may have been narrowed to one resource's scopes).
            var grantedScopes = stored.GetClaims(ResourceGrantAudiences.GrantedScopesClaim) is { Length: > 0 } kept ? kept : stored.GetScopes();
            var grantedResources = stored.GetClaims(ResourceGrantAudiences.GrantedResourcesClaim);
            var result = await grants.EvaluateAsync(new GrantContextContracts(request.ClientId!, userId, stored.GetClaim("sid"), amr, grantedScopes,
                request.IsRefreshTokenGrantType()), ct);
            if (result.Decision is not { } decision) return Fail(result.Error!, result.ErrorDescription!);

            var authTime = long.TryParse(stored.GetClaim(Claims.AuthenticationTime), out var at) ? DateTimeOffset.FromUnixTimeSeconds(at) : time.GetUtcNow();
            // RFC 8707: with resources involved, the access token gets one audience and that resource's scopes.
            var named = request.GetResources().ToList();
            ResourceSelectionAudiences? selection = null;
            if (named.Count > 0 || grantedResources.Length > 0)
            {
                selection = ResourceSelectionAudiences.Select(named, grantedResources, grantedScopes,
                    await ValidateResourceHandlerAudiences.PermittedAsync(applications, request.ClientId, ct));
                if (selection.Error is not null) return Fail(selection.Error, selection.Description!);
            }
            var scopes = selection?.Resource is null ? grantedScopes : selection.Scopes.ToImmutableArray();
            var resources = selection?.Resource is { } resource ? new List<string> { resource } : await TokenPrincipalFactory.ResourcesAsync(scopeManager, scopes, ct);
            // Re-issued from a fresh decision so role, group and profile changes reach the client at the next refresh.
            var principal = TokenPrincipalFactory.Create(decision, scopes, resources, stored.GetClaim("sid"), amr, authTime,
                grantedResources: grantedResources, grantedScopes: grantedScopes);
            principal.SetAuthorizationId(stored.GetAuthorizationId());
            // Entitlements are computed at every issuance (code, refresh, device), so a refresh picks up access changes.
            // The tenant whose authorization services the token is meant for: its tenant_id claim, else the application's tenant.
            var authzTenant = Guid.TryParse(principal.GetClaim("tenant_id"), out var claimed) ? claimed : decision.Application.TenantId;
            await entitlements.ApplyAsync(principal, authzTenant, $"user:{userId}", request.ClientId!, scopes, ct);
            await registrations.TouchAsync(request.ClientId, ct); // self-registered clients in use are kept
            return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        if (request.IsTokenExchangeGrantType()) return await ExchangeTokenAsync(request, ct);
        if (request.GrantType == NexidScopes.CibaGrantType) return await BackchannelTokenAsync(request, ct);

        return Fail(Errors.UnsupportedGrantType, "The grant type is not supported.");
    }

    /// <summary>
    /// OpenID Connect CIBA: the client collects the tokens of a backchannel authentication request once the user has
    /// approved it (<c>authorization_pending</c> / <c>slow_down</c> until then). The user's access is evaluated now,
    /// exactly as for an authorization code, with the authentication methods of the approval.
    /// </summary>
    private async Task<IActionResult> BackchannelTokenAsync(OpenIddictRequest request, CancellationToken ct)
    {
        var redemption = await ciba.RedeemAsync(request.ClientId!, (string?)request["auth_req_id"], ct);
        if (redemption.Approved is not { UserId: { } userId } approved) return Fail(redemption.Error ?? Errors.InvalidGrant, redemption.Description ?? "The request is not valid.");

        var result = await grants.EvaluateAsync(new GrantContextContracts(request.ClientId!, userId, null, approved.Amr, approved.Scopes, false), ct);
        if (result.Decision is not { } decision) return Fail(Errors.AccessDenied, result.ErrorDescription!);

        IReadOnlyCollection<string> scopes = approved.Scopes;
        List<string> resources;
        if (approved.Resource is { } resource)
        {
            var selection = ResourceSelectionAudiences.Select([resource], [], approved.Scopes,
                await ValidateResourceHandlerAudiences.PermittedAsync(applications, request.ClientId, ct));
            if (selection.Error is not null) return Fail(selection.Error, selection.Description!);
            scopes = selection.Scopes;
            resources = [resource];
        }
        else
        {
            resources = await TokenPrincipalFactory.ResourcesAsync(scopeManager, scopes.ToImmutableArray(), ct);
        }
        var principal = TokenPrincipalFactory.Create(decision, scopes, resources, null, approved.Amr, approved.DecidedAt ?? time.GetUtcNow(),
            grantedResources: approved.Resource is null ? null : [approved.Resource], grantedScopes: approved.Scopes);
        var authzTenant = Guid.TryParse(principal.GetClaim("tenant_id"), out var claimed) ? claimed : decision.Application.TenantId;
        await entitlements.ApplyAsync(principal, authzTenant, $"user:{userId}", request.ClientId!, scopes.ToImmutableArray(), ct);
        await audit.RecordAsync(new AuditEntryAuditing("oauth.token.ciba")
        {
            TenantId = approved.TenantId, ActorType = "client", ActorId = request.ClientId, TargetType = "user", TargetId = userId.ToString(),
            Data = new { requestId = approved.Id, scopes, resources, via = approved.DecidedVia },
        }, ct);
        return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    /// <summary>
    /// Claims of the subject token that are not carried into an exchanged token: protocol claims OpenIddict sets itself,
    /// the actor chain (rebuilt), entitlements computed for the original client, and Nexid's private grant claims.
    /// </summary>
    private static bool Carried(Claim claim) =>
        !claim.Type.StartsWith("oi_", StringComparison.Ordinal) && !claim.Type.StartsWith("authz_", StringComparison.Ordinal)
        && !claim.Type.StartsWith("nexid_", StringComparison.Ordinal)
        && claim.Type is not (Claims.Audience or Claims.Scope or "scp" or Claims.ExpiresAt or Claims.IssuedAt or Claims.NotBefore or Claims.JwtId
            or Claims.Issuer or Claims.Actor or "may_act" or Claims.ClientId or Claims.AuthorizedParty);

    /// <summary>RFC 8693: an access token issued for an API this client serves, swapped for one to call another API.</summary>
    private async Task<IActionResult> ExchangeTokenAsync(OpenIddictRequest request, CancellationToken ct)
    {
        if (await grants.EnterClientTenantAsync(request.ClientId, ct) is null) return Fail(Errors.InvalidClient, "The application is not available.");
        var authenticated = await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        if (authenticated.Principal is not { } subject || subject.GetClaim(Claims.Subject) is not { } sub)
            return Fail(Errors.InvalidGrant, "The subject token is not valid.");
        var actorPrincipal = authenticated.Properties?.GetParameter<ClaimsPrincipal>(OpenIddictServerAspNetCoreConstants.Properties.ActorTokenPrincipal);
        var actor = actorPrincipal?.GetClaim(Claims.Subject) is { } actorSub
            ? new TokenExchangeService.ActorToken(actorSub, actorPrincipal.GetPresenters().FirstOrDefault())
            : null;

        var outcome = await exchanges.DecideAsync(request.ClientId!, request.SubjectTokenType,
            new TokenExchangeService.SubjectToken(sub, [.. subject.GetAudiences(), .. subject.GetResources()], subject.GetScopes(), subject.GetClaim(Claims.Actor),
                subject.GetClaim("may_act"), subject.GetExpirationDate(), subject.GetPresenters().FirstOrDefault()),
            actor, ValidateResourceHandlerAudiences.Targets(request).Single(), request.GetScopes(),
            await ValidateResourceHandlerAudiences.PermittedAsync(applications, request.ClientId, ct), ct);
        if (!outcome.Allowed) return Fail(outcome.Error!, outcome.Description!);

        // The same user (or client) as the subject token, for the target API only, with the actor chain when delegated.
        var identity = new ClaimsIdentity(TokenValidationParameters.DefaultAuthenticationType, Claims.Name, Claims.Role);
        foreach (var claim in subject.Claims.Where(Carried)) identity.AddClaim(new Claim(claim.Type, claim.Value, claim.ValueType));
        identity.SetScopes(outcome.Scopes);
        identity.SetResources(outcome.Resource);
        if (outcome.Act is { } act) identity.SetClaim(Claims.Actor, act);
        var principal = new ClaimsPrincipal(identity);
        principal.SetAccessTokenLifetime(outcome.Lifetime);
        principal.SetDestinations(_ => [Destinations.AccessToken]);
        return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    private ForbidResult Fail(string error, string description) =>
        Forbid(authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
            properties: new AuthenticationProperties(new Dictionary<string, string?>
            {
                [OpenIddictServerAspNetCoreConstants.Properties.Error] = error,
                [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = description,
            }));
}
