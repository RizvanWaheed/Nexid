using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Persistence;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Scim.Application.Abstractions;
using Nexid.Protocol.Scim.Domain;

namespace Nexid.Protocol.Scim.Infrastructure.Persistence;

public sealed class ScimDbContextPersistence(DbContextOptions<ScimDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), IScimDbContextAbstractions
{
    public const string SchemaName = "scim";
    public override string Schema => SchemaName;

    public DbSet<ScimClient> Clients => Set<ScimClient>();

    protected override void ConfigureModel(ModelBuilder b) => b.Entity<ScimClient>(e =>
    {
        e.ToTable("Clients");
        e.Property(x => x.TokenHash).HasMaxLength(64);
        e.HasIndex(x => x.TokenHash).IsUnique();
    });
}
