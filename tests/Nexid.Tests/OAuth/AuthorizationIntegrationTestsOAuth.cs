using System.Security.Claims;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;
using Nexid.Protocol.OAuth.Domain;
using Nexid.Protocols.OpenIddict;
using Nexid.Protocols.OpenIddict.Authorization;
using Nexid.Auth.SharedKernel;
using OpenIddict.Abstractions;
using Nexid.Common.SharedKernel;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Nexid.Tests.OAuth;

public sealed class AuthorizationIntegrationTestsOAuth
{
    [Fact]
    public void Clients_may_be_allowed_only_known_authorization_scopes()
    {
        AuthorizationScopePolicy.Validate(["authz.check", "authz.entitlements"]);
        AuthorizationScopePolicy.Validate(null);
        Assert.Throws<DomainValidationExceptionDomain>(() => AuthorizationScopePolicy.Validate(["authz.superuser"]));
        Assert.Equal(NexidScopes.ClientGrantable, AuthorizationScopePolicy.Allowed);
    }

    [Fact]
    public void Entitlement_claims_get_access_token_and_optionally_id_token_destinations()
    {
        var identity = new ClaimsIdentity(TokenValidationParameters.DefaultAuthenticationType, Claims.Name, Claims.Role);
        identity.SetClaim(Claims.Subject, "u-1");
        var principal = new ClaimsPrincipal(identity);
        principal.SetDestinations(_ => [Destinations.AccessToken]);

        TokenEntitlementsAuthorization.Add(principal, new Dictionary<string, JsonElement>
        {
            ["authz_mode"] = JsonSerializer.SerializeToElement("token"),
            ["authz_roles"] = JsonSerializer.SerializeToElement(new[] { "editor", "viewer" }),
            ["authz_rev"] = JsonSerializer.SerializeToElement(new Dictionary<string, long> { ["rbac"] = 7 }),
        }, idToken: true);

        Assert.Equal("token", principal.GetClaim("authz_mode"));
        Assert.Equal(new[] { "editor", "viewer" }, principal.GetClaims("authz_roles"));
        var destinations = principal.GetDestinations();
        Assert.Contains(Destinations.IdentityToken, destinations["authz_roles"]);
        Assert.Contains(Destinations.AccessToken, destinations["authz_rev"]);
    }
}
