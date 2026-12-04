using Nexid.Auth.SharedKernel;

namespace Nexid.Directory.Application.Contracts;

public sealed record GroupMembershipViewContracts(Guid GroupId, string Name, AssignmentSourceDomain Source, DateTimeOffset AddedAt, DateTimeOffset? ExpiresAt);
