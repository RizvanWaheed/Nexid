using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Nexid.Auth.Password.Domain;

namespace Nexid.Auth.Password.Application.Abstractions;

/// <summary>Persistence port of the Auth.Password service (implemented by <c>PasswordDbContextPersistence</c> in Infrastructure).</summary>
public interface IPasswordDbContextAbstractions
{
    DbSet<PasswordCredential> Credentials { get; }
    DbSet<VerificationToken> Tokens { get; }
    DatabaseFacade Database { get; }
    ChangeTracker ChangeTracker { get; }
    EntityEntry<TEntity> Entry<TEntity>(TEntity entity) where TEntity : class;
    DbSet<TEntity> Set<TEntity>() where TEntity : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
