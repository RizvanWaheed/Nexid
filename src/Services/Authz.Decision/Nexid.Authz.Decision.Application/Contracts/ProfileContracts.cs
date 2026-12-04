using System.Text.Json;
using Nexid.Authz.Decision.Domain;

namespace Nexid.Authz.Decision.Application.Contracts;

/// <summary>PUT <c>/v1/decision/profile</c>. Omitted fields keep the defaults.</summary>
public sealed record AccessProfileInputContracts(
    IReadOnlyList<string> EnabledModels,
    EntitlementDelivery Delivery = EntitlementDelivery.Api,
    IReadOnlyList<string>? Content = null,
    IReadOnlyList<string>? Attributes = null,
    bool IncludeInIdToken = false,
    bool AllTokens = false,
    int MaxTokenBytes = 4096,
    int CacheSeconds = 3600,
    int? Version = null);

/// <param name="Warnings">Configuration that the profile overrides, e.g. bindings naming a disabled model.</param>
public sealed record AccessProfileViewContracts(
    IReadOnlyList<string> EnabledModels,
    EntitlementDelivery Delivery,
    IReadOnlyList<string> Content,
    IReadOnlyList<string> Attributes,
    bool IncludeInIdToken,
    bool AllTokens,
    int MaxTokenBytes,
    int CacheSeconds,
    int Version,
    DateTimeOffset? UpdatedAt,
    string? UpdatedBy,
    IReadOnlyList<string> Warnings)
{
    public static AccessProfileViewContracts From(AccessProfile p, IReadOnlyList<string> warnings) =>
        new(p.EnabledModels, p.Delivery, p.Content, p.Attributes, p.IncludeInIdToken, p.AllTokens, p.MaxTokenBytes, p.CacheSeconds, p.Version,
            p.UpdatedAt, p.UpdatedBy, warnings);
}

/// <summary>A subject's entitlements as served by the API (and stored in Redis).</summary>
public sealed record EntitlementsViewContracts(
    string Subject,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Groups,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<string> DeniedPermissions,
    IReadOnlyDictionary<string, JsonElement> Attributes,
    IReadOnlyDictionary<string, long> Revisions,
    DateTimeOffset ComputedAt,
    EntitlementDelivery Delivery,
    bool Cached)
{
    public static EntitlementsViewContracts From(SubjectEntitlements e, EntitlementDelivery delivery, bool cached) =>
        new(e.Subject, e.Roles, e.Groups, e.Permissions, e.DeniedPermissions, e.Attributes, e.Revisions, e.ComputedAt, delivery, cached);
}

/// <summary>POST <c>/internal/v1/token-entitlements</c>: called by Nexid's token endpoint while it issues a token.</summary>
/// <param name="Subject"><c>user:{sub}</c> or <c>client:{client_id}</c>.</param>
public sealed record TokenEntitlementsRequestContracts(string Subject, string ClientId, IReadOnlyList<string>? Scopes = null,
    Dictionary<string, JsonElement>? Properties = null);

/// <param name="Apply">False when the tenant delivers entitlements by API, or the client did not ask for them.</param>
/// <param name="Claims">Claims to add (JSON values: strings, arrays, objects).</param>
/// <param name="IdToken">Also add them to the ID token.</param>
public sealed record TokenEntitlementsResponseContracts(bool Apply, string Mode, IReadOnlyDictionary<string, JsonElement> Claims, bool IdToken,
    bool Overage = false, string? Error = null);
