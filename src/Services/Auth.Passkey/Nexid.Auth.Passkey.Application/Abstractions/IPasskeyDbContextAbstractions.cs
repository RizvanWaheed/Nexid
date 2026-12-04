using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Nexid.Auth.Passkey.Domain;

namespace Nexid.Auth.Passkey.Application.Abstractions;

/// <summary>Persistence port of the Auth.Passkey service (implemented by <c>PasskeyDbContextPersistence</c> in Infrastructure).</summary>
public interface IPasskeyDbContextAbstractions
{
    DbSet<WebAuthnCredential> Credentials { get; }
    DatabaseFacade Database { get; }
    ChangeTracker ChangeTracker { get; }
    EntityEntry<TEntity> Entry<TEntity>(TEntity entity) where TEntity : class;
    DbSet<TEntity> Set<TEntity>() where TEntity : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
