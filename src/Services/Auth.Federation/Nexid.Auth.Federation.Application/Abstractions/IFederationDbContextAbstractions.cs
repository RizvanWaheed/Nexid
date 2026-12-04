using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Nexid.Auth.Federation.Domain;

namespace Nexid.Auth.Federation.Application.Abstractions;

/// <summary>Persistence port of the Auth.Federation service (implemented by <c>FederationDbContextPersistence</c> in Infrastructure).</summary>
public interface IFederationDbContextAbstractions
{
    DbSet<ExternalIdentityProvider> Providers { get; }
    DbSet<ExternalLogin> Logins { get; }
    DatabaseFacade Database { get; }
    ChangeTracker ChangeTracker { get; }
    EntityEntry<TEntity> Entry<TEntity>(TEntity entity) where TEntity : class;
    DbSet<TEntity> Set<TEntity>() where TEntity : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
