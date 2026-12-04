namespace Nexid.Auth.Contracts;

/// <summary>Entitlement that will be certified in an access review.</summary>
public sealed record ReviewSourceItemContracts(Guid UserId, Guid? RoleAssignmentId, Guid? GroupId, string Label);
