namespace Nexid.Auth.Contracts;

public sealed record ProvisionedGroupContracts(Guid Id, string DisplayName, string? ExternalId, IReadOnlyList<ProvisionedRefContracts> Members, DateTimeOffset CreatedAt);
