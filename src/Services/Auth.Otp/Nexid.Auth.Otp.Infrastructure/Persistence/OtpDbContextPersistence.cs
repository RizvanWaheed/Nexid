using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Otp.Application.Abstractions;
using Nexid.Auth.Otp.Domain;
using Nexid.Auth.Persistence;
using Nexid.Auth.Tenancy;

namespace Nexid.Auth.Otp.Infrastructure.Persistence;

public sealed class OtpDbContextPersistence(DbContextOptions<OtpDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), IOtpDbContextAbstractions
{
    public const string SchemaName = "otp";
    public override string Schema => SchemaName;

    public DbSet<OtpFactor> Factors => Set<OtpFactor>();
    public DbSet<OtpChallenge> Challenges => Set<OtpChallenge>();
    public DbSet<PushDevice> Devices => Set<PushDevice>();
    public DbSet<PushActivation> Activations => Set<PushActivation>();
    public DbSet<PushChallenge> PushChallenges => Set<PushChallenge>();

    protected override void ConfigureModel(ModelBuilder b)
    {
        b.Entity<OtpFactor>(e =>
        {
            e.Property(x => x.DestinationProtected).HasMaxLength(512);
            e.Property(x => x.DestinationHint).HasMaxLength(32);
            e.HasIndex(x => new { x.UserId, x.Channel }).IsUnique();
        });
        b.Entity<OtpChallenge>(e =>
        {
            e.Property(x => x.CodeHash).HasMaxLength(64);
            e.Property(x => x.LinkTokenHash).HasMaxLength(64);
            e.Property(x => x.BrowserBindingHash).HasMaxLength(64);
            e.Property(x => x.DestinationProtected).HasMaxLength(512);
            e.Property(x => x.ReturnUrl).HasMaxLength(2048);
            e.HasIndex(x => x.LinkTokenHash);
            e.HasIndex(x => new { x.UserId, x.CreatedAt });
            e.HasIndex(x => x.ExpiresAt);
        });
        b.Entity<PushDevice>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Platform).HasMaxLength(16);
            e.Property(x => x.PublicKey).HasMaxLength(512);
            e.Property(x => x.PushTokenProtected).HasMaxLength(2048);
            e.HasIndex(x => x.UserId);
        });
        b.Entity<PushActivation>(e =>
        {
            e.Property(x => x.CodeHash).HasMaxLength(64);
            e.HasIndex(x => x.CodeHash);
            e.HasIndex(x => x.UserId);
        });
        b.Entity<PushChallenge>(e =>
        {
            e.Property(x => x.IpAddress).HasMaxLength(64);
            e.Property(x => x.UserAgent).HasMaxLength(256);
            e.Property(x => x.Kind).HasMaxLength(16);
            e.Property(x => x.Context).HasMaxLength(4000);
            e.HasIndex(x => new { x.UserId, x.Status });
            e.HasIndex(x => x.ExpiresAt);
        });
    }
}
