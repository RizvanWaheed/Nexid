using System.Text.Json;
using Nexid.Auth.SharedKernel;

namespace Nexid.Protocols.OpenIddict.Audiences;

/// <summary>
/// RFC 8707 resource indicators: how a resource identifier is normalised, and how a client's permitted resources reach
/// both protocol services. The OAuth service writes them into the client's OpenIddict application as a setting
/// (<see cref="SettingKey"/>: identifier → the scopes that resource accepts); the shared validation handler and the token
/// endpoints read them from there, so authorize (OIDC service) and token (OAuth service) apply the same rules.
/// </summary>
public static class ResourceGrantAudiences
{
    /// <summary>OpenIddict application setting holding the client's permitted resources as JSON.</summary>
    public const string SettingKey = "nexid:resources";

    /// <summary>OpenIddict application setting with the display names of those resources (identifier → name), for consent.</summary>
    public const string NamesSettingKey = "nexid:resource-names";

    /// <summary>Private claims (no destination) kept in authorization codes and refresh tokens: the original grant.</summary>
    public const string GrantedResourcesClaim = "nexid_granted_resources";
    public const string GrantedScopesClaim = "nexid_granted_scopes";

    /// <summary>The <c>invalid_target</c> error of RFC 8707 §2.</summary>
    public const string InvalidTarget = "invalid_target";

    /// <summary>Scopes kept in a resource-bound access token besides the resource's own: they concern the grant, not the API.</summary>
    public static readonly IReadOnlySet<string> GrantScopes = new HashSet<string>(StringComparer.Ordinal) { "openid", "offline_access" };

    /// <summary>The canonical form of a resource identifier (see <see cref="ResourceIndicatorDomain.Normalize"/>), or null.</summary>
    public static string? Normalize(string? identifier) => ResourceIndicatorDomain.Normalize(identifier);

    public static IReadOnlyDictionary<string, IReadOnlyList<string>> Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Empty;
        try
        {
            var raw = JsonSerializer.Deserialize<Dictionary<string, List<string>>>(json);
            return raw is null ? Empty : raw.ToDictionary(p => p.Key, p => (IReadOnlyList<string>)p.Value, StringComparer.Ordinal);
        }
        catch (JsonException)
        {
            return Empty;
        }
    }

    public static string Serialize(IReadOnlyDictionary<string, IReadOnlyList<string>> resources) =>
        JsonSerializer.Serialize(resources.OrderBy(p => p.Key, StringComparer.Ordinal).ToDictionary(p => p.Key, p => p.Value.Order(StringComparer.Ordinal).ToList()));

    public static IReadOnlyDictionary<string, string> ParseNames(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new Dictionary<string, string>();
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new Dictionary<string, string>();
        }
        catch (JsonException)
        {
            return new Dictionary<string, string>();
        }
    }

    private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> Empty = new Dictionary<string, IReadOnlyList<string>>();
}
