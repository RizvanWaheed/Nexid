using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Domain;

public sealed class GroupMembership : ITenantOwnedDomain
{
    public Guid GroupId { get; set; }
    public Group? Group { get; set; }
    public Guid UserId { get; set; }
    public User? User { get; set; }
    public Guid TenantId { get; set; }
    public DateTimeOffset AddedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ExpiresAt { get; set; }
    public AssignmentSourceDomain Source { get; set; } = AssignmentSourceDomain.Direct;
    public Guid? AccessRequestId { get; set; }
}
