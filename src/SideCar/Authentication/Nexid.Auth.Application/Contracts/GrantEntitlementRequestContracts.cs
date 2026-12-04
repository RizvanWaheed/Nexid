using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Contracts;

public sealed record GrantEntitlementRequestContracts(Guid UserId, Guid? AppRoleId, Guid? GroupId, DateTimeOffset? ExpiresAt, AssignmentSourceDomain Source, Guid? AccessRequestId, Guid? GrantedBy);
