using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Nexid.Governance.Domain;

namespace Nexid.Governance.Application.Abstractions;

/// <summary>Persistence port of the Governance service (implemented by <c>GovernanceDbContextPersistence</c> in Infrastructure).</summary>
public interface IGovernanceDbContextAbstractions
{
    DbSet<AccessRequest> AccessRequests { get; }
    DbSet<AccessReviewCampaign> Campaigns { get; }
    DbSet<AccessReviewItem> ReviewItems { get; }
    DatabaseFacade Database { get; }
    ChangeTracker ChangeTracker { get; }
    EntityEntry<TEntity> Entry<TEntity>(TEntity entity) where TEntity : class;
    DbSet<TEntity> Set<TEntity>() where TEntity : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
