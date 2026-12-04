using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Persistence;
using Nexid.Auth.Tenancy;
using Nexid.Tenant.Application.Abstractions;
using Nexid.Common.Persistence;
using TenantEntity = Nexid.Tenant.Domain.Tenant;

namespace Nexid.Tenant.Infrastructure.Persistence;

public sealed class TenantDbContextPersistence(DbContextOptions<TenantDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), ITenantDbContextAbstractions
{
    public const string SchemaName = "tenant";
    public override string Schema => SchemaName;

    public DbSet<TenantEntity> Tenants => Set<TenantEntity>();

    protected override void ConfigureModel(ModelBuilder b)
    {
        b.Entity<TenantEntity>(e =>
        {
            e.Property(x => x.Slug).HasMaxLength(63);
            e.Property(x => x.Name).HasMaxLength(256);
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasOne(x => x.Parent).WithMany(x => x.Children).HasForeignKey(x => x.ParentTenantId).OnDelete(DeleteBehavior.Restrict);
            e.Ignore(x => x.Limits);
            e.Ignore(x => x.Languages);
            e.OwnsJson(x => x.Branding, Dialect);
            e.OwnsJson(x => x.PasswordPolicy, Dialect);
            e.OwnsJson(x => x.SessionPolicy, Dialect);
            e.OwnsJson(x => x.Registration, Dialect);
            e.OwnsJson(x => x.Localization, Dialect);
        });
    }
}
