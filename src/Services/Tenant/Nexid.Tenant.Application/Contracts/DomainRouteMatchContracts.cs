namespace Nexid.Tenant.Application.Contracts;

public sealed record DomainRouteMatchContracts(string Domain, string StartPath, string ProviderName, bool ForceSso);
