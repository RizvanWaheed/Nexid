using Nexid.Auth.SharedKernel;
using Nexid.Directory.Domain;

namespace Nexid.Directory.Application.Contracts;

public sealed record AssignmentViewContracts(Guid Id, string Role, Guid? UserId, Guid? GroupId, string? User, string? Group, AssignmentSourceDomain Source, DateTimeOffset GrantedAt, DateTimeOffset? ExpiresAt);
