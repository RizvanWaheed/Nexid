using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Nexid.Auth.Ldap.Domain;

namespace Nexid.Auth.Ldap.Application.Abstractions;

/// <summary>Persistence port of the Auth.Ldap service (implemented by <c>LdapDbContextPersistence</c> in Infrastructure).</summary>
public interface ILdapDbContextAbstractions
{
    DbSet<LdapConnector> Connectors { get; }
    DatabaseFacade Database { get; }
    ChangeTracker ChangeTracker { get; }
    EntityEntry<TEntity> Entry<TEntity>(TEntity entity) where TEntity : class;
    DbSet<TEntity> Set<TEntity>() where TEntity : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
