using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Persistence;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.LdapServer.Application.Abstractions;
using Nexid.Protocol.LdapServer.Domain;

namespace Nexid.Protocol.LdapServer.Infrastructure.Persistence;

public sealed class LdapServerDbContextPersistence(DbContextOptions<LdapServerDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), ILdapServerDbContextAbstractions
{
    public const string SchemaName = "ldapserver";
    public override string Schema => SchemaName;

    public DbSet<LdapApplicationConfig> Applications => Set<LdapApplicationConfig>();
    public DbSet<LdapServiceAccount> ServiceAccounts => Set<LdapServiceAccount>();

    protected override void ConfigureModel(ModelBuilder b)
    {
        b.Entity<LdapApplicationConfig>(e =>
        {
            e.ToTable("Applications");
            e.Property(x => x.Organization).HasMaxLength(63);
            e.HasIndex(x => new { x.TenantId, x.Organization }).IsUnique();
            e.HasIndex(x => x.ApplicationId).IsUnique();
        });
        b.Entity<LdapServiceAccount>(e =>
        {
            e.ToTable("ServiceAccounts");
            e.Property(x => x.Name).HasMaxLength(64);
            e.HasIndex(x => new { x.ApplicationId, x.Name }).IsUnique();
        });
    }
}
