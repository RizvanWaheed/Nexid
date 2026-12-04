namespace Nexid.Auth.Contracts;

public sealed record ProvisionedUserPageContracts(int Total, IReadOnlyList<ProvisionedUserContracts> Items);
