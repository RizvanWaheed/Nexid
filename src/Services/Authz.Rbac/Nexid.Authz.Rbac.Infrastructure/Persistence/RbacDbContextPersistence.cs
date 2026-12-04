using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Persistence;
using Nexid.Authz.Tenancy;
using Nexid.Authz.Rbac.Application.Abstractions;
using Nexid.Authz.Rbac.Domain;

namespace Nexid.Authz.Rbac.Infrastructure.Persistence;

/// <summary>Schema <c>authz_rbac</c> (PostgreSQL, SQL Server) or table prefix <c>authz_rbac_</c> (Oracle, MySQL).</summary>
public sealed class RbacDbContextPersistence(DbContextOptions<RbacDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), IRbacDbContextAbstractions
{
    public const string SchemaName = "authz_rbac";
    public override string Schema => SchemaName;

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<RoleAssignment> Assignments => Set<RoleAssignment>();
    public DbSet<SodConstraint> SodConstraints => Set<SodConstraint>();

    protected override void ConfigureModel(ModelBuilder b)
    {
        b.Entity<Role>(e =>
        {
            e.ToTable("roles");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(64);
            e.Property(x => x.DisplayName).HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.AssignableScope).HasMaxLength(512);
            e.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
        });
        b.Entity<RoleAssignment>(e =>
        {
            e.ToTable("assignments");
            e.HasKey(x => x.Id);
            e.Property(x => x.Subject).HasMaxLength(330);
            e.Property(x => x.Role).HasMaxLength(64);
            e.Property(x => x.Scope).HasMaxLength(512);
            e.Property(x => x.Reason).HasMaxLength(500);
            e.Property(x => x.CreatedBy).HasMaxLength(300);
            e.HasIndex(x => new { x.TenantId, x.Subject });
            e.HasIndex(x => new { x.TenantId, x.Role });
        });
        b.Entity<SodConstraint>(e =>
        {
            e.ToTable("sod_constraints");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(64);
            e.Property(x => x.Description).HasMaxLength(2000);
            e.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
        });
    }
}
