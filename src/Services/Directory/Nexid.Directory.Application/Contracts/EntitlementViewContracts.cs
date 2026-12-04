using Nexid.Auth.SharedKernel;

namespace Nexid.Directory.Application.Contracts;

public sealed record EntitlementViewContracts(Guid? RoleAssignmentId, Guid? GroupId, Guid? ApplicationId, string? ApplicationName, string Name, string Kind,
    AssignmentSourceDomain Source, DateTimeOffset GrantedAt, DateTimeOffset? ExpiresAt, bool ViaGroup);
