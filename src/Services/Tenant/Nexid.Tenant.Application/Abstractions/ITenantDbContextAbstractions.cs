using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using TenantEntity = Nexid.Tenant.Domain.Tenant;

namespace Nexid.Tenant.Application.Abstractions;

/// <summary>Persistence port of the Tenant service (implemented by <c>TenantDbContextPersistence</c> in Infrastructure).</summary>
public interface ITenantDbContextAbstractions
{
    DbSet<TenantEntity> Tenants { get; }
    DbSet<Nexid.Tenant.Domain.DomainRoute> DomainRoutes { get; }
    DatabaseFacade Database { get; }
    ChangeTracker ChangeTracker { get; }
    EntityEntry<TEntity> Entry<TEntity>(TEntity entity) where TEntity : class;
    DbSet<TEntity> Set<TEntity>() where TEntity : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
