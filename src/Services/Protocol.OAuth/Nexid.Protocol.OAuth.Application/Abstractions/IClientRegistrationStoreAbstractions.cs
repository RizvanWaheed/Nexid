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
}
