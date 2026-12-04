namespace Nexid.Directory.Application.Contracts;

public sealed record MembersInputContracts(List<Guid> UserIds, DateTimeOffset? ExpiresAt);
