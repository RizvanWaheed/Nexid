using System.Collections.Immutable;
using System.Globalization;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using Nexid.Auth.Contracts;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Nexid.Protocols.OpenIddict;

/// <summary>Turns a policy decision (released claims) plus session facts into an OpenIddict principal with claim destinations.</summary>
public static class TokenPrincipalFactory
{
    /// <param name="grantedResources">
    /// RFC 8707: the resources named at authorization and the scopes the user granted, kept as private claims (in codes and
    /// refresh tokens only) so each token request can bind an access token to one of them while the grant stays whole.
    /// </param>
    public static ClaimsPrincipal Create(AppPolicyDecisionContracts decision, IEnumerable<string> scopes, IEnumerable<string> resources,
        string? sessionId, IEnumerable<string> amr, DateTimeOffset authTime, IEnumerable<string>? grantedResources = null, IEnumerable<string>? grantedScopes = null)
    {
        var identity = new ClaimsIdentity(TokenValidationParameters.DefaultAuthenticationType, Claims.Name, Claims.Role);
        var destinations = new Dictionary<string, (bool Id, bool Access)>(StringComparer.Ordinal);
        foreach (var claim in decision.Claims)
        {
            identity.SetClaims(claim.Type, claim.Values.ToImmutableArray());
            destinations[claim.Type] = (claim.IdToken, claim.AccessToken);
        }
        identity.SetClaim("sid", sessionId);
        identity.AddClaim(new Claim(Claims.AuthenticationTime, authTime.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture), ClaimValueTypes.Integer64));
        identity.SetClaims("amr", amr.Distinct(StringComparer.Ordinal).ToImmutableArray());
        foreach (var session in new[] { "sid", "amr", Claims.AuthenticationTime }) destinations[session] = (true, true);
        KeepGrant(identity, destinations, grantedResources, grantedScopes);

        var principal = new ClaimsPrincipal(identity);
        principal.SetScopes(scopes);
        principal.SetResources(resources);
        principal.SetDestinations(c => destinations.TryGetValue(c.Type, out var d)
            ? (d.Access, d.Id) switch
            {
                (true, true) => [Destinations.AccessToken, Destinations.IdentityToken],
                (true, false) => [Destinations.AccessToken],
                (false, true) => [Destinations.IdentityToken],
                _ => [],
            }
            : [Destinations.AccessToken]);
        return principal;
    }

    /// <summary>Adds the private grant claims (no destination: they never appear in access or identity tokens).</summary>
    public static void KeepGrant(ClaimsIdentity identity, IDictionary<string, (bool Id, bool Access)> destinations, IEnumerable<string>? grantedResources,
        IEnumerable<string>? grantedScopes)
    {
        if (grantedResources?.ToImmutableArray() is { Length: > 0 } resources)
            identity.SetClaims(Audiences.ResourceGrantAudiences.GrantedResourcesClaim, resources);
        if (grantedScopes?.ToImmutableArray() is { Length: > 0 } scopes)
            identity.SetClaims(Audiences.ResourceGrantAudiences.GrantedScopesClaim, scopes);
        destinations[Audiences.ResourceGrantAudiences.GrantedResourcesClaim] = (false, false);
        destinations[Audiences.ResourceGrantAudiences.GrantedScopesClaim] = (false, false);
    }

    public static async Task<List<string>> ResourcesAsync(IOpenIddictScopeManager scopes, ImmutableArray<string> granted, CancellationToken ct)
    {
        var resources = new List<string>();
        await foreach (var r in scopes.ListResourcesAsync(granted, ct)) if (r is not null) resources.Add(r);
        return resources;
    }
}
