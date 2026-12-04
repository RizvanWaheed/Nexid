namespace Nexid.Tenant.Application.Contracts;

/// <summary>
/// The organisation's access-control profile, owned by the authorization services (decision point) and edited here
/// from the console.
/// </summary>
/// <param name="EnabledModels"><c>rbac</c>, <c>groups</c>, <c>abac</c>, <c>rebac</c>.</param>
/// <param name="Delivery"><c>api</c> (applications ask after authentication), <c>token</c> (claims), <c>cache</c> (Redis + reference claim).</param>
/// <param name="Content"><c>roles</c>, <c>groups</c>, <c>permissions</c>, <c>attributes</c>.</param>
public sealed record AuthorizationProfileViewContracts(
    IReadOnlyList<string> EnabledModels,
    string Delivery,
    IReadOnlyList<string> Content,
    IReadOnlyList<string> Attributes,
    bool IncludeInIdToken,
    bool AllTokens,
    int MaxTokenBytes,
    int CacheSeconds,
    int Version,
    DateTimeOffset? UpdatedAt,
    IReadOnlyList<string> Warnings);
