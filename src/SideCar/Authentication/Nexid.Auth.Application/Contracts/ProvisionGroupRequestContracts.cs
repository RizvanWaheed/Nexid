namespace Nexid.Auth.Contracts;

/// <param name="MemberIds">Full member set; null leaves membership unchanged.</param>
public sealed record ProvisionGroupRequestContracts(string DisplayName, string? ExternalId, IReadOnlyList<Guid>? MemberIds, Guid? ConnectorId);
