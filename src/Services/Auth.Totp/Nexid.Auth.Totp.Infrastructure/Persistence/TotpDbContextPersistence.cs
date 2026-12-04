using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Totp.Application.Abstractions;
using Nexid.Auth.Totp.Domain;
using Nexid.Auth.Persistence;
using Nexid.Auth.Tenancy;

namespace Nexid.Auth.Totp.Infrastructure.Persistence;

public sealed class TotpDbContextPersistence(DbContextOptions<TotpDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), ITotpDbContextAbstractions
{
    public const string SchemaName = "totp";
    public override string Schema => SchemaName;

    public DbSet<TotpEnrollment> Enrollments => Set<TotpEnrollment>();
    public DbSet<RecoveryCode> RecoveryCodes => Set<RecoveryCode>();

    protected override void ConfigureModel(ModelBuilder b)
    {
        b.Entity<TotpEnrollment>(e => e.HasKey(x => x.UserId));
        b.Entity<RecoveryCode>(e =>
        {
            e.Property(x => x.CodeHash).HasMaxLength(64);
            e.HasIndex(x => new { x.UserId, x.CodeHash });
        });
    }
}
