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
    public static ClaimsPrincipal Create(AppPolicyDecisionContracts decision, IEnumerable<string> scopes, IEnumerable<string> resources,
        string? sessionId, IEnumerable<string> amr, DateTimeOffset authTime)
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

    public static async Task<List<string>> ResourcesAsync(IOpenIddictScopeManager scopes, ImmutableArray<string> granted, CancellationToken ct)
    {
        var resources = new List<string>();
        await foreach (var r in scopes.ListResourcesAsync(granted, ct)) resources.Add(r);
        return resources;
    }
}
