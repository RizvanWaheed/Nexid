using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Nexid.Auth.Otp.Domain;

namespace Nexid.Auth.Otp.Application.Abstractions;

/// <summary>Persistence port of the Auth.Otp service (implemented by <c>OtpDbContextPersistence</c> in Infrastructure).</summary>
public interface IOtpDbContextAbstractions
{
    DbSet<OtpFactor> Factors { get; }
    DbSet<OtpChallenge> Challenges { get; }
    DbSet<PushDevice> Devices { get; }
    DbSet<PushActivation> Activations { get; }
    DbSet<PushChallenge> PushChallenges { get; }
    DatabaseFacade Database { get; }
    ChangeTracker ChangeTracker { get; }
    EntityEntry<TEntity> Entry<TEntity>(TEntity entity) where TEntity : class;
    DbSet<TEntity> Set<TEntity>() where TEntity : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
