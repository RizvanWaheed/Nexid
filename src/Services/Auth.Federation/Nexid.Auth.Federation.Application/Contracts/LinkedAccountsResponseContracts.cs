namespace Nexid.Auth.Federation.Application.Contracts;

public sealed record LinkedAccountsResponseContracts(IReadOnlyList<LinkedAccountViewContracts> Links, IReadOnlyList<AvailableProviderViewContracts> AvailableProviders);
