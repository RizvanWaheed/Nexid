using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Nexid.Session.Domain;

namespace Nexid.Session.Application.Abstractions;

/// <summary>Persistence port of the Session service (implemented by <c>SessionDbContextPersistence</c> in Infrastructure).</summary>
public interface ISessionDbContextAbstractions
{
    DbSet<UserSession> Sessions { get; }
    DbSet<PendingLogin> PendingLogins { get; }
    DbSet<UserFactor> UserFactors { get; }
    DbSet<ConsumedAssertion> ConsumedAssertions { get; }
    DatabaseFacade Database { get; }
    ChangeTracker ChangeTracker { get; }
    EntityEntry<TEntity> Entry<TEntity>(TEntity entity) where TEntity : class;
    DbSet<TEntity> Set<TEntity>() where TEntity : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
