using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Persistence;
using Nexid.Common.Persistence.Providers;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.WsFederation.Application.Abstractions;
using Nexid.Protocol.WsFederation.Domain;
using Nexid.Common.Persistence;

namespace Nexid.Protocol.WsFederation.Infrastructure.Persistence;

public sealed class WsFedDbContextPersistence(DbContextOptions<WsFedDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), IWsFedDbContextAbstractions
{
    public const string SchemaName = "wsfed";
    public override string Schema => SchemaName;

    public DbSet<WsFedRelyingParty> RelyingParties => Set<WsFedRelyingParty>();
    public DbSet<WsFedParticipation> Participations => Set<WsFedParticipation>();
    public DbSet<WsFedSigningKey> SigningKeys => Set<WsFedSigningKey>();

    protected override void ConfigureModel(ModelBuilder b)
    {
        b.Entity<WsFedRelyingParty>(e =>
        {
            e.ToTable("RelyingParties");
            e.Property(x => x.Realm).HasMaxLength(1024);
            e.HasIndex(x => new { x.TenantId, x.Realm }).IsUnique();
            e.HasIndex(x => x.ApplicationId).IsUnique();
        });
        b.Entity<WsFedParticipation>(e =>
        {
            e.ToTable("Participations");
            e.HasIndex(x => x.SessionId);
            e.HasIndex(x => x.CreatedAt);
        });
        b.Entity<WsFedSigningKey>(e =>
        {
            e.ToTable("SigningKeys");
            e.HasUniqueIndexWhere(Dialect, IndexConditionProviders.IsTrue(nameof(WsFedSigningKey.IsActive)), nameof(WsFedSigningKey.TenantId));
        });
    }
}
