using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Decision.Domain;

/// <summary>How a tenant's applications receive a user's (or client's) entitlements after authentication.</summary>
public enum EntitlementDelivery
{
    /// <summary>Nothing in the token: applications call the decision point (AuthZEN) or the entitlements API.</summary>
    Api = 0,

    /// <summary>Entitlements are claims of the access token (and optionally the ID token), up to a size limit.</summary>
    Token = 1,

    /// <summary>Entitlements are written to Redis at token issuance; the token carries only a reference (<c>authz_ctx</c>).</summary>
    Cache = 2,
}

/// <summary>
/// A tenant's access-control profile: which models it uses and how entitlements reach its applications.
/// A tenant without a stored profile gets <see cref="Defaults"/> (every model, delivery by API).
/// </summary>
public sealed class AccessProfile : ITenantOwnedDomain
{
    /// <summary>What can be delivered as entitlements, and which model provides it.</summary>
    public static readonly IReadOnlyDictionary<string, string[]> ContentSources = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        [EntitlementContent.Roles] = ["rbac"],
        [EntitlementContent.Groups] = ["groups"],
        [EntitlementContent.Permissions] = ["rbac", "groups"],
        [EntitlementContent.Attributes] = ["abac"],
    };

    public Guid TenantId { get; set; }

    /// <summary>Access-control models in use: <c>rbac</c>, <c>groups</c>, <c>abac</c>, <c>rebac</c>.</summary>
    public List<string> EnabledModels { get; set; } = ["abac", "rbac", "groups", "rebac"];

    public EntitlementDelivery Delivery { get; set; } = EntitlementDelivery.Api;

    /// <summary>What is delivered: <c>roles</c>, <c>groups</c>, <c>permissions</c>, <c>attributes</c>.</summary>
    public List<string> Content { get; set; } = [EntitlementContent.Roles, EntitlementContent.Groups, EntitlementContent.Permissions];

    /// <summary>ABAC subject attributes delivered when <c>attributes</c> is in <see cref="Content"/> (e.g. department, clearance).</summary>
    public List<string> Attributes { get; set; } = [];

    /// <summary>
    /// Token delivery: also put the claims in the ID token. Cache delivery: also put the reference there.
    /// </summary>
    public bool IncludeInIdToken { get; set; }

    /// <summary>
    /// Deliver for every token of the tenant; otherwise only for clients that request the scope
    /// <c>authz.entitlements</c>.
    /// </summary>
    public bool AllTokens { get; set; }

    /// <summary>Token delivery: largest size of the entitlement claims (JSON bytes); above it the cache is used instead.</summary>
    public int MaxTokenBytes { get; set; } = 4096;

    /// <summary>Cache delivery (and overflow): lifetime of a Redis entry in seconds; match the access-token lifetime.</summary>
    public int CacheSeconds { get; set; } = 3600;

    public int Version { get; set; } = 1;
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    public static AccessProfile Defaults() => new();

    public bool Enabled(string model) => EnabledModels.Contains(model, StringComparer.Ordinal);

    /// <summary>The models that must be asked to produce <see cref="Content"/>, restricted to enabled ones.</summary>
    public IReadOnlyList<string> EntitlementModels() =>
        Content.SelectMany(c => ContentSources.GetValueOrDefault(c) ?? []).Distinct(StringComparer.Ordinal).Where(Enabled).ToList();
}

public static class EntitlementContent
{
    public const string Roles = "roles";
    public const string Groups = "groups";
    public const string Permissions = "permissions";
    public const string Attributes = "attributes";

    public static readonly IReadOnlyList<string> All = [Roles, Groups, Permissions, Attributes];
}
