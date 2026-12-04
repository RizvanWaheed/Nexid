using System.Text.Json;

namespace Nexid.Authz.Contracts;

/// <summary>
/// Ask an engine for a subject's coarse-grained entitlements (POST <c>/internal/v1/entitlements</c>): what can be put in
/// a token or a cache entry. Fine-grained, resource-specific questions still go to the decision point.
/// </summary>
/// <param name="Groups">The subject's groups, resolved once by the decision point (RBAC uses them for group assignments).</param>
/// <param name="Attributes">ABAC: the stored subject attributes to return (none when empty).</param>
public sealed record EntitlementsRequestContracts(
    string Subject,
    Dictionary<string, JsonElement>? Properties = null,
    IReadOnlyList<string>? Groups = null,
    IReadOnlyList<string>? Attributes = null);

/// <summary>
/// One engine's share. Permissions are <c>type:action</c>, followed by <c>@scope</c> when not granted at the root
/// (<c>document:write@/org/acme/sales</c>). Roles assigned below the root are <c>role@scope</c>.
/// </summary>
public sealed record EngineEntitlementsContracts(
    string Engine,
    long Revision,
    IReadOnlyList<string>? Roles = null,
    IReadOnlyList<string>? Groups = null,
    IReadOnlyList<string>? Permissions = null,
    IReadOnlyList<string>? DeniedPermissions = null,
    Dictionary<string, JsonElement>? Attributes = null);

/// <summary>What the engines need to know about a tenant's access-control profile (GET <c>/internal/v1/profile</c>).</summary>
public sealed record ProfileSummaryContracts(IReadOnlyList<string> EnabledModels, long Revision);

/// <summary>Formatting shared by the engines and the decision point.</summary>
public static class EntitlementFormatContracts
{
    public static string Scoped(string value, string scope) => scope is "/" or "" ? value : $"{value}@{scope}";
}

/// <summary>
/// Redis keys of the authorization platform (inside the <c>nexid-authz:</c> instance prefix of the distributed cache;
/// StackExchange.Redis stores each entry as a hash whose <c>data</c> field holds the JSON).
/// </summary>
public static class CacheKeysContracts
{
    public const string InstanceName = "nexid-authz:";

    /// <summary>Current revision of a model for a tenant, published by the service after every committed write.</summary>
    public static string Revision(Guid tenant, string model) => $"rev:{tenant:N}:{model}";

    /// <summary>Entitlements of a subject (<c>user:…</c>, <c>client:…</c>), written by the decision point.</summary>
    public static string Entitlements(Guid tenant, string subject) => $"ent:{tenant:N}:{subject}";
}
