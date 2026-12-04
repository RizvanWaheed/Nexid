using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Persistence;
using Nexid.Authz.Tenancy;
using Nexid.Authz.Groups.Application.Abstractions;
using Nexid.Authz.Groups.Domain;

namespace Nexid.Authz.Groups.Infrastructure.Persistence;

/// <summary>Schema <c>authz_groups</c> (PostgreSQL, SQL Server) or table prefix <c>authz_groups_</c> (Oracle, MySQL).</summary>
public sealed class GroupsDbContextPersistence(DbContextOptions<GroupsDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), IGroupsDbContextAbstractions
{
    public const string SchemaName = "authz_groups";
    public override string Schema => SchemaName;

    public DbSet<Group> Groups => Set<Group>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<GroupGrant> Grants => Set<GroupGrant>();

    protected override void ConfigureModel(ModelBuilder b)
    {
        b.Entity<Group>(e =>
        {
            e.ToTable("groups");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(128);
            e.Property(x => x.DisplayName).HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.Rule).HasMaxLength(8192);
            e.Property(x => x.ExternalId).HasMaxLength(256);
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Source).HasConversion<string>().HasMaxLength(16);
            e.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.Source, x.ExternalId });
        });
        b.Entity<Membership>(e =>
        {
            e.ToTable("memberships");
            e.HasKey(x => x.Id);
            e.Property(x => x.Group).HasMaxLength(128);
            e.Property(x => x.Member).HasMaxLength(330);
            e.Property(x => x.AddedBy).HasMaxLength(300);
            e.HasIndex(x => new { x.TenantId, x.Group, x.Member }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.Member });
        });
        b.Entity<GroupGrant>(e =>
        {
            e.ToTable("grants");
            e.HasKey(x => x.Id);
            e.Property(x => x.Group).HasMaxLength(128);
            e.Property(x => x.Permission).HasMaxLength(130);
            e.Property(x => x.Scope).HasMaxLength(512);
            e.Property(x => x.Effect).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Reason).HasMaxLength(500);
            e.Property(x => x.CreatedBy).HasMaxLength(300);
            e.HasIndex(x => new { x.TenantId, x.Group });
        });
    }
}
