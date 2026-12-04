using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Rebac.Domain;

/// <summary>An immutable version of a tenant's schema; the highest version is in force.</summary>
public sealed class SchemaVersion : ITenantOwnedDomain
{
    public Guid TenantId { get; set; }
    public int Version { get; set; }
    public required string Text { get; set; }
    public long Revision { get; set; }
    public required string CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
