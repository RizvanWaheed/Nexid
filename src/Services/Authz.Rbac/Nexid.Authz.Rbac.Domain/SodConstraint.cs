using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Rbac.Domain;

/// <summary>
/// Static separation of duty (NIST SSD): no subject may hold more than <see cref="MaxRoles"/> of <see cref="Roles"/>
/// at overlapping scopes (directly or through inheritance). Enforced when roles are assigned; existing violations are
/// reported by <c>GET /v1/rbac/sod/violations</c>.
/// </summary>
public sealed class SodConstraint : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public List<string> Roles { get; set; } = [];
    public int MaxRoles { get; set; } = 1;
    public DateTimeOffset CreatedAt { get; set; }
}
