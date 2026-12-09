using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Auth.SharedKernel;

namespace Nexid.Protocol.OAuth.Application.Abstractions;

/// <summary>Port over the authorization server's client store (OpenIddict in Infrastructure).</summary>
public interface IClientRegistrationStoreAbstractions
{
    Task<bool> ExistsAsync(string clientId, CancellationToken ct);
    /// <returns>The store's application id and the generated secret (confidential clients only).</returns>
    Task<(string StoreId, string? Secret)> CreateAsync(string clientId, string displayName, ApplicationKindDomain kind, OAuthSettingsInputContracts settings, CancellationToken ct);
    Task UpdateAsync(string storeId, string displayName, ApplicationKindDomain kind, OAuthSettingsInputContracts settings, CancellationToken ct);
    Task<string> RotateSecretAsync(string storeId, CancellationToken ct);
    Task<OAuthSettingsViewContracts> GetAsync(string storeId, string clientId, ApplicationKindDomain kind, CancellationToken ct);
    Task DeleteAsync(string storeId, CancellationToken ct);

    /// <summary>
    /// RFC 8707: writes the client's permitted resources (identifier → accepted scopes, and display names) into its
    /// OpenIddict application, and lets it request those scopes. Replaces what was there.
    /// </summary>
    Task SetResourcesAsync(string storeId, IReadOnlyDictionary<string, IReadOnlyList<string>> resources, IReadOnlyDictionary<string, string> names,
        CancellationToken ct);

    /// <summary>Makes sure API resource scopes exist in the scope store, so clients may request them.</summary>
    Task EnsureScopesAsync(IEnumerable<string> scopes, CancellationToken ct);

    /// <summary>Checks a confidential client's secret (constant-time, by the store); false for unknown or public clients.</summary>
    Task<bool> AuthenticateAsync(string clientId, string clientSecret, CancellationToken ct);

    /// <summary>
    /// What a client may ask for outside an authorization request (CIBA): the scopes it has permission for (with
    /// <c>openid</c>, and <c>offline_access</c> when it may refresh) and its API resources with their scopes (RFC 8707).
    /// </summary>
    Task<(IReadOnlySet<string> Scopes, IReadOnlyDictionary<string, IReadOnlyList<string>> Resources)> PermittedAsync(string clientId, CancellationToken ct);
}
