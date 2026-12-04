namespace Nexid.Tenant.Application.Contracts;

/// <param name="StartPath">Where the browser starts the redirect to the provider (Federation or SAML service).</param>
public sealed record LoginProviderViewContracts(Guid Id, string DisplayName, string Kind, string StartPath);
