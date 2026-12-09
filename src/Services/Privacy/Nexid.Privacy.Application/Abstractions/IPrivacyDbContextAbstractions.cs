using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Nexid.Privacy.Domain;

namespace Nexid.Privacy.Application.Abstractions;

/// <summary>Persistence port of the Privacy service (implemented by <c>PrivacyDbContextPersistence</c> in Infrastructure).</summary>
public interface IPrivacyDbContextAbstractions
{
    DbSet<DataSubjectRequest> Requests { get; }
    DbSet<ConsentPurpose> Purposes { get; }
    DbSet<ConsentRecord> Records { get; }
    DatabaseFacade Database { get; }
    ChangeTracker ChangeTracker { get; }
    EntityEntry<TEntity> Entry<TEntity>(TEntity entity) where TEntity : class;
    DbSet<TEntity> Set<TEntity>() where TEntity : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
