using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Nexid.Bio.Domain;

namespace Nexid.Bio.Abstractions;

/// <summary>Persistence port of a modality service (implemented by <c>BiometricDbContextPersistence</c>), schema <c>bio_{modality}</c>.</summary>
public interface IBiometricDbContextAbstractions
{
    DbSet<BiometricTemplate> Templates { get; }
    DbSet<SubjectReplica> SubjectReplicas { get; }
    DbSet<BiometricOperation> Operations { get; }
    Guid CurrentTenantId { get; }
    DatabaseFacade Database { get; }
    ChangeTracker ChangeTracker { get; }
    EntityEntry<TEntity> Entry<TEntity>(TEntity entity) where TEntity : class;
    DbSet<TEntity> Set<TEntity>() where TEntity : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
