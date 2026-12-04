using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Nexid.Directory.Domain;

namespace Nexid.Directory.Application.Abstractions;

/// <summary>Persistence port of the Directory service (implemented by <c>DirectoryDbContextPersistence</c> in Infrastructure).</summary>
public interface IDirectoryDbContextAbstractions
{
    DbSet<User> Users { get; }
    DbSet<Group> Groups { get; }
    DbSet<GroupMembership> GroupMemberships { get; }
    DbSet<ApplicationRef> Applications { get; }
    DbSet<AppRole> AppRoles { get; }
    DbSet<RoleAssignment> RoleAssignments { get; }
    DatabaseFacade Database { get; }
    ChangeTracker ChangeTracker { get; }
    EntityEntry<TEntity> Entry<TEntity>(TEntity entity) where TEntity : class;
    DbSet<TEntity> Set<TEntity>() where TEntity : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
