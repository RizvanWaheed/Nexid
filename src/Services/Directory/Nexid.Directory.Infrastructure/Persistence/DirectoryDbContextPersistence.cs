using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Persistence;
using Nexid.Common.Persistence.Providers;
using Nexid.Auth.Tenancy;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Domain;
using Nexid.Common.Persistence;

namespace Nexid.Directory.Infrastructure.Persistence;

public sealed class DirectoryDbContextPersistence(DbContextOptions<DirectoryDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), IDirectoryDbContextAbstractions
{
    public const string SchemaName = "directory";
    public override string Schema => SchemaName;

    public DbSet<User> Users => Set<User>();
    public DbSet<Group> Groups => Set<Group>();
    public DbSet<GroupMembership> GroupMemberships => Set<GroupMembership>();
    public DbSet<ApplicationRef> Applications => Set<ApplicationRef>();
    public DbSet<AppRole> AppRoles => Set<AppRole>();
    public DbSet<RoleAssignment> RoleAssignments => Set<RoleAssignment>();

    protected override void ConfigureModel(ModelBuilder b)
    {
        b.Entity<User>(e =>
        {
            e.Property(x => x.UserName).HasMaxLength(256);
            e.Property(x => x.NormalizedUserName).HasMaxLength(256);
            e.Property(x => x.Email).HasMaxLength(256);
            e.Property(x => x.NormalizedEmail).HasMaxLength(256);
            e.HasIndex(x => new { x.TenantId, x.NormalizedUserName }).IsUnique();
            e.HasUniqueIndexWhere(Dialect, IndexConditionProviders.NotNull(nameof(User.NormalizedEmail)), nameof(User.TenantId), nameof(User.NormalizedEmail));
            e.HasIndex(x => new { x.TenantId, x.SourceConnectorId, x.ExternalId });
            e.HasIndex(x => new { x.TenantId, x.Status });
        });
        b.Entity<Group>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(256);
            e.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.SourceConnectorId, x.ExternalId });
        });
        b.Entity<GroupMembership>(e =>
        {
            e.HasKey(x => new { x.GroupId, x.UserId });
            e.HasOne(x => x.Group).WithMany(x => x.Members).HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.ExpiresAt);
        });
        b.Entity<ApplicationRef>(e => e.Property(x => x.Id).ValueGeneratedNever());
        b.Entity<AppRole>(e => e.HasIndex(x => new { x.ApplicationId, x.Name }).IsUnique());
        b.Entity<RoleAssignment>(e =>
        {
            e.HasOne(x => x.AppRole).WithMany().HasForeignKey(x => x.AppRoleId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.TenantId, x.UserId });
            e.HasIndex(x => new { x.TenantId, x.GroupId });
            e.HasIndex(x => x.ExpiresAt);
            e.HasExactlyOneOf(Dialect, "CK_RoleAssignment_Principal", nameof(RoleAssignment.UserId), nameof(RoleAssignment.GroupId));
        });
    }
}
