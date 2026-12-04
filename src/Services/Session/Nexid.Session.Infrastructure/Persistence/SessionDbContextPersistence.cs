using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Persistence;
using Nexid.Auth.Tenancy;
using Nexid.Session.Application.Abstractions;
using Nexid.Session.Domain;

namespace Nexid.Session.Infrastructure.Persistence;

public sealed class SessionDbContextPersistence(DbContextOptions<SessionDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), ISessionDbContextAbstractions
{
    public const string SchemaName = "session";
    public override string Schema => SchemaName;

    public DbSet<UserSession> Sessions => Set<UserSession>();
    public DbSet<PendingLogin> PendingLogins => Set<PendingLogin>();
    public DbSet<UserFactor> UserFactors => Set<UserFactor>();
    public DbSet<ConsumedAssertion> ConsumedAssertions => Set<ConsumedAssertion>();

    protected override void ConfigureModel(ModelBuilder b)
    {
        b.Entity<UserSession>(e =>
        {
            e.Property(x => x.TokenHash).HasMaxLength(64);
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.UserId, x.RevokedAt });
            e.HasIndex(x => x.ExpiresAt);
        });
        b.Entity<PendingLogin>(e => e.HasIndex(x => x.ExpiresAt));
        b.Entity<UserFactor>(e =>
        {
            e.HasKey(x => new { x.UserId, x.Method });
            e.Property(x => x.Method).HasMaxLength(32);
        });
        b.Entity<ConsumedAssertion>(e =>
        {
            e.HasKey(x => x.TokenId);
            e.Property(x => x.TokenId).HasMaxLength(64);
            e.HasIndex(x => x.ExpiresAt);
        });
    }
}
