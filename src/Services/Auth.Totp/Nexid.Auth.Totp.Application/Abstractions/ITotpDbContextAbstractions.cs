using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Nexid.Auth.Totp.Domain;

namespace Nexid.Auth.Totp.Application.Abstractions;

/// <summary>Persistence port of the Auth.Totp service (implemented by <c>TotpDbContextPersistence</c> in Infrastructure).</summary>
public interface ITotpDbContextAbstractions
{
    DbSet<TotpEnrollment> Enrollments { get; }
    DbSet<RecoveryCode> RecoveryCodes { get; }
    DatabaseFacade Database { get; }
    ChangeTracker ChangeTracker { get; }
    EntityEntry<TEntity> Entry<TEntity>(TEntity entity) where TEntity : class;
    DbSet<TEntity> Set<TEntity>() where TEntity : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
