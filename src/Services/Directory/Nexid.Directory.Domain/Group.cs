using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Domain;

public sealed class Group : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public IdentitySourceDomain Source { get; set; } = IdentitySourceDomain.Local;
    public Guid? SourceConnectorId { get; set; }
    public string? ExternalId { get; set; }
    public bool Requestable { get; set; }
    public Guid? OwnerUserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<GroupMembership> Members { get; set; } = [];
}
