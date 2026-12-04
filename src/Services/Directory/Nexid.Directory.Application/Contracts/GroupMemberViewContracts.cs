using Nexid.Auth.SharedKernel;

namespace Nexid.Directory.Application.Contracts;

public sealed record GroupMemberViewContracts(Guid UserId, string UserName, string? DisplayName, UserStatusDomain Status, AssignmentSourceDomain Source, DateTimeOffset AddedAt, DateTimeOffset? ExpiresAt);
