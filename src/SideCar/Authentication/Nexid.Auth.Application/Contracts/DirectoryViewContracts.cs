namespace Nexid.Auth.Contracts;

/// <summary>Snapshot of a tenant's directory for one application (only assigned users when the app requires assignment).</summary>
public sealed record DirectoryViewContracts(IReadOnlyList<DirectoryViewUserContracts> Users, IReadOnlyList<DirectoryViewGroupContracts> Groups, DateTimeOffset GeneratedAt);
