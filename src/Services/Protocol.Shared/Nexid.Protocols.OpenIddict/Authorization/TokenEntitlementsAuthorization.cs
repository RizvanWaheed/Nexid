using System.Collections.Immutable;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nexid.Auth.Authorization;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Nexid.Protocols.OpenIddict.Authorization;

/// <summary>
/// Adds the tenant's entitlement claims (<c>authz_*</c>) to a token being issued, per the tenant's access profile in
/// the authorization services:
/// <list type="bullet">
/// <item><b>token</b>: roles, groups, permissions, attributes as claims (up to the profile's size limit);</item>
/// <item><b>cache</b>: <c>authz_ctx</c> naming the Redis entry written by the decision service;</item>
/// <item><b>api</b>: nothing (applications ask after authentication).</item>
/// </list>
/// Issuance never fails because of authorization: when the services are unavailable the token gets
/// <c>authz_mode=api</c> and no entitlements, so applications fall back to asking (a missing claim grants nothing).
/// </summary>
public sealed class TokenEntitlementsAuthorization(AuthorizationPlatformClientAuthorization client, IOptions<AuthorizationPlatformOptionsAuthorization> options, ILogger<TokenEntitlementsAuthorization> logger)
{
    public const string Mode = "authz_mode";

    /// <summary>Request and answer of the decision service's <c>/internal/v1/token-entitlements</c>.</summary>
    public sealed record Request(string Subject, string ClientId, IReadOnlyList<string> Scopes);

    public sealed record Response(bool Apply, string Mode, Dictionary<string, JsonElement>? Claims, bool IdToken, bool Overage = false, string? Error = null);

    public async Task ApplyAsync(ClaimsPrincipal principal, Guid tenantId, string subject, string clientId, IEnumerable<string> scopes, CancellationToken ct)
    {
        if (!options.Value.Enabled || !client.IsConfigured) return;
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(ct);
        budget.CancelAfter(TimeSpan.FromMilliseconds(Math.Clamp(options.Value.TimeoutMilliseconds, 100, 10_000)));
        Response? answer;
        try
        {
            answer = await client.SendAsync<Response>(HttpMethod.Post, "internal/v1/token-entitlements", tenantId,
                new Request(subject, clientId, scopes.ToList()), budget.Token);
            if (answer.Error is { } error) logger.LogWarning("Token entitlements for {Subject} degraded to api: {Error}", subject, error);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Token entitlements unavailable for tenant {Tenant}; issuing the token without them", tenantId);
            answer = null;
        }

        var claims = answer switch
        {
            null => new Dictionary<string, JsonElement> { [Mode] = JsonSerializer.SerializeToElement("api") },
            { Apply: false } => null,
            _ => answer.Claims,
        };
        if (claims is null || claims.Count == 0) return;
        Add(principal, claims, answer?.IdToken == true);
    }

    /// <summary>Adds the claims and gives them their destinations (access token, and the ID token when asked).</summary>
    public static void Add(ClaimsPrincipal principal, IReadOnlyDictionary<string, JsonElement> claims, bool idToken)
    {
        var identity = (ClaimsIdentity)principal.Identity!;
        var destinations = principal.GetDestinations().ToBuilder();
        ImmutableArray<string> targets = idToken ? [Destinations.AccessToken, Destinations.IdentityToken] : [Destinations.AccessToken];
        foreach (var (type, value) in claims)
        {
            identity.RemoveClaims(type);
            switch (value.ValueKind)
            {
                case JsonValueKind.String:
                    identity.SetClaim(type, value.GetString());
                    break;
                case JsonValueKind.Array when value.EnumerateArray().All(v => v.ValueKind == JsonValueKind.String):
                    identity.SetClaims(type, value.EnumerateArray().Select(v => v.GetString()!).ToImmutableArray());
                    break;
                default:
                    identity.SetClaim(type, value);
                    break;
            }
            destinations[type] = targets;
        }
        principal.SetDestinations(destinations.ToImmutable());
    }
}
