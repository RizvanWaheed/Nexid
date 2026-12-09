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
    public DbSet<Nexid.Tenant.Domain.DomainRoute> DomainRoutes => Set<Nexid.Tenant.Domain.DomainRoute>();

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
            e.Ignore(x => x.SignInMethodsPolicy);
            e.Ignore(x => x.Residency);
            e.OwnsJson(x => x.Branding, Dialect);
            e.OwnsJson(x => x.PasswordPolicy, Dialect);
            e.OwnsJson(x => x.SessionPolicy, Dialect);
            e.OwnsJson(x => x.Registration, Dialect);
            e.OwnsJson(x => x.Localization, Dialect);
            e.OwnsJson(x => x.SignInMethods, Dialect);
            e.OwnsJson(x => x.DataResidency, Dialect);
        });
        b.Entity<Nexid.Tenant.Domain.DomainRoute>(e =>
        {
            e.Property(x => x.Domain).HasMaxLength(253);
            e.Property(x => x.ProviderKind).HasMaxLength(8);
            e.Property(x => x.ProviderName).HasMaxLength(256);
            e.Property(x => x.VerificationToken).HasMaxLength(64);
            e.HasIndex(x => new { x.TenantId, x.Domain }).IsUnique();
        });
    }
}
