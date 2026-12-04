using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nexid.Authz.Client;

/// <summary>Where a subject's entitlements came from.</summary>
public enum EntitlementSourceModel
{
    /// <summary>Claims of the caller's token (<c>authz_mode=token</c>).</summary>
    Token,

    /// <summary>The platform's Redis entry named by <c>authz_ctx</c> (<c>authz_mode=cache</c>).</summary>
    Cache,

    /// <summary>The entitlements API (<c>authz_mode=api</c>, no claim, a stale or missing cache entry).</summary>
    Api,

    /// <summary>Nothing could be obtained: every check is false (fail closed).</summary>
    Unavailable,
}

/// <summary>
/// Coarse-grained entitlements of the caller, delivered according to the tenant's access profile. Permissions are
/// <c>type:action</c> or <c>type:action@scope</c>; patterns may use <c>*</c>; a denied permission always wins.
/// Resource-specific questions (ReBAC relationships, ABAC policies over the resource) still need
/// <see cref="IAuthzClient.EvaluateAsync"/>.
/// </summary>
public sealed record EntitlementsModel(
    [property: JsonPropertyName("subject")] string SubjectModel,
    [property: JsonPropertyName("roles")] IReadOnlyList<string> Roles,
    [property: JsonPropertyName("groups")] IReadOnlyList<string> Groups,
    [property: JsonPropertyName("permissions")] IReadOnlyList<string> Permissions,
    [property: JsonPropertyName("deniedPermissions")] IReadOnlyList<string> DeniedPermissions,
    [property: JsonPropertyName("attributes")] IReadOnlyDictionary<string, JsonElement> Attributes,
    [property: JsonPropertyName("revisions")] IReadOnlyDictionary<string, long> Revisions)
{
    [JsonIgnore] public EntitlementSourceModel Source { get; init; } = EntitlementSourceModel.Api;

    public static EntitlementsModel None(string subject) =>
        new(subject, [], [], [], [], new Dictionary<string, JsonElement>(), new Dictionary<string, long>()) { Source = EntitlementSourceModel.Unavailable };

    /// <summary>The role is held at the scope (or above it). Roles assigned below the root appear as <c>role@scope</c>.</summary>
    public bool HasRole(string role, string scope = "/") =>
        Roles.Any(r => Split(r) is var (name, at) && name == role && Covers(at, scope));

    public bool InGroup(string group) => Groups.Contains(group, StringComparer.Ordinal);

    /// <summary>Granted by a role or group grant covering the scope, and not denied by a group grant covering it.</summary>
    public bool HasPermission(string resourceType, string action, string scope = "/") =>
        Permissions.Any(p => Matches(p, resourceType, action, scope)) && !DeniedPermissions.Any(p => Matches(p, resourceType, action, scope));

    /// <summary><c>"document:read"</c> or <c>"document:read@/org/acme"</c>.</summary>
    public bool HasPermission(string permission)
    {
        var (value, scope) = Split(permission);
        var colon = value.IndexOf(':');
        return colon > 0 && HasPermission(value[..colon], value[(colon + 1)..], scope);
    }

    public string? Attribute(string name) =>
        Attributes.TryGetValue(name, out var v) ? v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetRawText() : null;

    private static bool Matches(string granted, string resourceType, string action, string scope)
    {
        var (pattern, at) = Split(granted);
        var colon = pattern.IndexOf(':');
        if (colon <= 0) return false;
        var (t, a) = (pattern[..colon], pattern[(colon + 1)..]);
        return (t == "*" || t == resourceType) && (a == "*" || a == action) && Covers(at, scope);
    }

    private static (string Value, string Scope) Split(string text)
    {
        var at = text.IndexOf('@');
        return at < 0 ? (text, "/") : (text[..at], text[(at + 1)..]);
    }

    /// <summary>A grant at <c>/org/acme</c> covers <c>/org/acme</c> and everything below it; <c>/</c> covers everything.</summary>
    public static bool Covers(string granted, string target) =>
        granted == "/" || target == granted || target.StartsWith(granted.TrimEnd('/') + "/", StringComparison.Ordinal);
}
