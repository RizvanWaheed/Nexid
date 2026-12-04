namespace Nexid.Common.Caching.Configuration;

/// <summary>Microsoft Entra ID authentication for Azure caches (<c>Cache:EntraId</c>). The identity must be added as a Redis
/// user of the cache (Authentication → Microsoft Entra Authentication).</summary>
public sealed class EntraIdOptionsConfiguration
{
    /// <summary>Client ID of a user-assigned managed identity. Empty: the default credential chain (system-assigned managed
    /// identity, workload identity, environment, or the developer's Azure CLI sign-in).</summary>
    public string? ManagedIdentityClientId { get; set; }
}
