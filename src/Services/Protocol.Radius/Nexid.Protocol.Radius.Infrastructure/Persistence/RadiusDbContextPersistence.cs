using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Persistence;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Radius.Application.Abstractions;
using Nexid.Protocol.Radius.Domain;

namespace Nexid.Protocol.Radius.Infrastructure.Persistence;

public sealed class RadiusDbContextPersistence(DbContextOptions<RadiusDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), IRadiusDbContextAbstractions
{
    public const string SchemaName = "radius";
    public override string Schema => SchemaName;

    public DbSet<RadiusClient> Clients => Set<RadiusClient>();

    protected override void ConfigureModel(ModelBuilder b) => b.Entity<RadiusClient>(e =>
    {
        e.ToTable("Clients");
        e.Property(x => x.Name).HasMaxLength(64);
        e.Property(x => x.Address).HasMaxLength(64);
        e.HasIndex(x => x.Address).IsUnique();
        e.HasIndex(x => new { x.ApplicationId, x.Name }).IsUnique();
        e.Ignore(x => x.Network);
    });
}
