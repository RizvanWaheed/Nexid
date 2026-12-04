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
using Nexid.Protocols.OpenIddict.Authorization;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Nexid.Protocol.OAuth.Api.Controllers;

/// <summary>
/// OAuth 2.0 token endpoint (RFC 6749): authorization_code (from the OIDC service), refresh_token, client_credentials and
/// device_code (RFC 8628). Introspection (RFC 7662) and revocation (RFC 7009) are served by OpenIddict without pass-through.
/// </summary>
[ApiExplorerSettings(IgnoreApi = true)]
[Authorize(Policy = PoliciesSecurity.Edge)]
public sealed class TokenController(GrantEvaluatorServices grants, IOpenIddictScopeManager scopeManager, TokenEntitlementsAuthorization entitlements, IAuditPublisherAuditing audit,
    TimeProvider time) : Controller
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
            var scopes = request.GetScopes();
            identity.SetScopes(scopes);
            identity.SetResources(await TokenPrincipalFactory.ResourcesAsync(scopeManager, scopes, ct));
            identity.SetDestinations(_ => [Destinations.AccessToken]);
            var clientPrincipal = new ClaimsPrincipal(identity);
            await entitlements.ApplyAsync(clientPrincipal, client.Tenant.Id, $"client:{request.ClientId}", request.ClientId!, scopes, ct);
            await audit.RecordAsync(new AuditEntryAuditing("oauth.token.client_credentials")
            {
                TenantId = client.Tenant.Id, ActorType = "client", ActorId = request.ClientId, TargetType = "application", TargetId = client.ApplicationId.ToString(),
                Data = new { scopes, authz = clientPrincipal.GetClaim(TokenEntitlementsAuthorization.Mode) },
            }, ct);
            return SignIn(clientPrincipal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        if (request.IsAuthorizationCodeGrantType() || request.IsRefreshTokenGrantType() || request.IsDeviceCodeGrantType())
        {
            var stored = (await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme)).Principal
                         ?? throw new InvalidOperationException("The grant principal cannot be retrieved.");
            if (!Guid.TryParse(stored.GetClaim(Claims.Subject), out var userId)) return Fail(Errors.InvalidGrant, "Unknown subject.");

            var amr = stored.GetClaims("amr");
            var result = await grants.EvaluateAsync(new GrantContextContracts(request.ClientId!, userId, stored.GetClaim("sid"), amr, stored.GetScopes(),
                request.IsRefreshTokenGrantType()), ct);
            if (result.Decision is not { } decision) return Fail(result.Error!, result.ErrorDescription!);

            var authTime = long.TryParse(stored.GetClaim(Claims.AuthenticationTime), out var at) ? DateTimeOffset.FromUnixTimeSeconds(at) : time.GetUtcNow();
            var scopes = stored.GetScopes();
            // Re-issued from a fresh decision so role, group and profile changes reach the client at the next refresh.
            var principal = TokenPrincipalFactory.Create(decision, scopes, await TokenPrincipalFactory.ResourcesAsync(scopeManager, scopes, ct),
                stored.GetClaim("sid"), amr, authTime);
            principal.SetAuthorizationId(stored.GetAuthorizationId());
            // Entitlements are computed at every issuance (code, refresh, device), so a refresh picks up access changes.
            // The tenant whose authorization services the token is meant for: its tenant_id claim, else the application's tenant.
            var authzTenant = Guid.TryParse(principal.GetClaim("tenant_id"), out var claimed) ? claimed : decision.Application.TenantId;
            await entitlements.ApplyAsync(principal, authzTenant, $"user:{userId}", request.ClientId!, scopes, ct);
            return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        return Fail(Errors.UnsupportedGrantType, "The grant type is not supported.");
    }

    private ForbidResult Fail(string error, string description) =>
        Forbid(authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
            properties: new AuthenticationProperties(new Dictionary<string, string?>
            {
                [OpenIddictServerAspNetCoreConstants.Properties.Error] = error,
                [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = description,
            }));
}
