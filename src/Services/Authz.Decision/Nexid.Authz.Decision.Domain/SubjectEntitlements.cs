using System.Text.Json;

namespace Nexid.Authz.Decision.Domain;

/// <summary>
/// A subject's coarse-grained entitlements, merged from the enabled models at the given revisions. This is what goes
/// into a token, a Redis entry or the entitlements API.
/// </summary>
public sealed record SubjectEntitlements(
    string Subject,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Groups,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<string> DeniedPermissions,
    IReadOnlyDictionary<string, JsonElement> Attributes,
    IReadOnlyDictionary<string, long> Revisions,
    DateTimeOffset ComputedAt)
{
    /// <summary>Stale when any model has a newer revision than the one these were computed at (unknown revisions are not stale).</summary>
    public bool IsStale(IReadOnlyDictionary<string, long> current) =>
        Revisions.Any(r => current.TryGetValue(r.Key, out var now) && now > r.Value);
}
