namespace Nexid.Auth.Contracts;

public sealed record RevokeEntitlementRequestContracts(Guid UserId, Guid? RoleAssignmentId, Guid? GroupId);
