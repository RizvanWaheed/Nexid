namespace Nexid.Tenant.Application.Contracts;

/// <summary>PUT <c>/api/admin/tenant/authorization</c>; validated by the authorization services.</summary>
public sealed record AuthorizationProfileInputContracts(
    IReadOnlyList<string> EnabledModels,
    string Delivery,
    IReadOnlyList<string>? Content,
    IReadOnlyList<string>? Attributes,
    bool IncludeInIdToken,
    bool AllTokens,
    int MaxTokenBytes,
    int CacheSeconds,
    int? Version);
