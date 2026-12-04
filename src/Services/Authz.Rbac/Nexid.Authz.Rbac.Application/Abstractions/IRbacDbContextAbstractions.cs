using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Rbac.Domain;

namespace Nexid.Authz.Rbac.Application.Abstractions;

/// <summary>Persistence port of the RBAC service (implemented by <c>RbacDbContextPersistence</c>).</summary>
public interface IRbacDbContextAbstractions
{
    DbSet<Role> Roles { get; }
    DbSet<RoleAssignment> Assignments { get; }
    DbSet<SodConstraint> SodConstraints { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
