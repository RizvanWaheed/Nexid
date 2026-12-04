namespace Nexid.Directory.Application.Contracts;

public sealed record AssignRoleRequestContracts(Guid AppRoleId, DateTimeOffset? ExpiresAt);
