using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Kerberos.Application.Abstractions;
using Nexid.Auth.Kerberos.Domain;
using Nexid.Auth.Persistence;
using Nexid.Auth.Tenancy;

namespace Nexid.Auth.Kerberos.Infrastructure.Persistence;

public sealed class KerberosDbContextPersistence(DbContextOptions<KerberosDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), IKerberosDbContextAbstractions
{
    public const string SchemaName = "kerberos";
    public override string Schema => SchemaName;

    public DbSet<KerberosRealm> Realms => Set<KerberosRealm>();

    protected override void ConfigureModel(ModelBuilder b) => b.Entity<KerberosRealm>(e =>
    {
        e.ToTable("Realms");
        e.Property(x => x.Realm).HasMaxLength(255);
        e.HasIndex(x => x.Realm).IsUnique();
    });
}
