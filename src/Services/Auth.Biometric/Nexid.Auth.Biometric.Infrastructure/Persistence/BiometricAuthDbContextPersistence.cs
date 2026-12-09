using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Persistence;
using Nexid.Auth.Tenancy;
using Nexid.Auth.Biometric.Application.Abstractions;
using Nexid.Auth.Biometric.Domain;

namespace Nexid.Auth.Biometric.Infrastructure.Persistence;

public sealed class BiometricAuthDbContextPersistence(DbContextOptions<BiometricAuthDbContextPersistence> options, ITenantContextTenancy tenant)
    : ServiceDbContextPersistence(options, tenant), IBiometricAuthDbContextAbstractions
{
    public const string SchemaName = "biometric";
    public override string Schema => SchemaName;

    public DbSet<BiometricLoginPolicy> Policies => Set<BiometricLoginPolicy>();
    public DbSet<BiometricFactor> Factors => Set<BiometricFactor>();

    protected override void ConfigureModel(ModelBuilder b)
    {
        b.Entity<BiometricLoginPolicy>(e =>
        {
            e.ToTable("login_policies");
            e.HasKey(x => x.TenantId);
        });
        b.Entity<BiometricFactor>(e =>
        {
            e.ToTable("factors");
            e.HasKey(x => x.Id);
            e.Property(x => x.Modality).HasMaxLength(32);
            e.Ignore(x => x.Method);
            e.HasIndex(x => new { x.TenantId, x.UserId, x.Modality }).IsUnique();
        });
    }
}
