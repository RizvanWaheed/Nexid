namespace Nexid.Tenant.Application.Contracts;

/// <param name="ProviderKind"><c>oidc</c> (federation service) or <c>saml</c>.</param>
public sealed record DomainRouteInputContracts(string Domain, string ProviderKind, Guid ProviderId, bool IncludeSubdomains, bool ForceSso);
