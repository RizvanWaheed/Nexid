namespace Nexid.Auth.Contracts;

public sealed record ProvisionedGroupPageContracts(int Total, IReadOnlyList<ProvisionedGroupContracts> Items);
