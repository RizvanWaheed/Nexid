using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Domain;

/// <summary>Grants an application role to a user or to every member of a group.</summary>
public sealed class RoleAssignment : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid AppRoleId { get; set; }
    public AppRole? AppRole { get; set; }
    public Guid? UserId { get; set; }
    public Guid? GroupId { get; set; }
    public AssignmentSourceDomain Source { get; set; } = AssignmentSourceDomain.Direct;
    public Guid? GrantedBy { get; set; }
    public DateTimeOffset GrantedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ExpiresAt { get; set; }
    public Guid? AccessRequestId { get; set; }
}
