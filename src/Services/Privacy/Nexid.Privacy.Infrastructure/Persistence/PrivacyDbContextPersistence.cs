using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Persistence;
using Nexid.Auth.Tenancy;
using Nexid.Privacy.Application.Abstractions;
using Nexid.Privacy.Domain;

namespace Nexid.Privacy.Infrastructure.Persistence;

public sealed class PrivacyDbContextPersistence(DbContextOptions<PrivacyDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), IPrivacyDbContextAbstractions
{
    public const string SchemaName = "privacy";
    public override string Schema => SchemaName;

    public DbSet<DataSubjectRequest> Requests => Set<DataSubjectRequest>();
    public DbSet<ConsentPurpose> Purposes => Set<ConsentPurpose>();
    public DbSet<ConsentRecord> Records => Set<ConsentRecord>();

    protected override void ConfigureModel(ModelBuilder b)
    {
        b.Entity<DataSubjectRequest>(e =>
        {
            e.Property(x => x.SubjectEmail).HasMaxLength(256);
            e.Property(x => x.Channel).HasMaxLength(32);
            e.HasIndex(x => new { x.TenantId, x.Status, x.DueAt });
            e.HasIndex(x => new { x.TenantId, x.UserId });
        });
        b.Entity<ConsentPurpose>(e =>
        {
            e.Property(x => x.Key).HasMaxLength(63);
            e.Property(x => x.Name).HasMaxLength(120);
            e.Property(x => x.Description).HasMaxLength(2000);
            e.HasIndex(x => new { x.TenantId, x.Key }).IsUnique();
        });
        b.Entity<ConsentRecord>(e =>
        {
            e.Property(x => x.PurposeKey).HasMaxLength(63);
            e.Property(x => x.Source).HasMaxLength(16);
            e.Property(x => x.IpAddress).HasMaxLength(64);
            e.Property(x => x.UserAgent).HasMaxLength(256);
            e.HasIndex(x => new { x.TenantId, x.UserId, x.PurposeId, x.RecordedAt });
            e.HasIndex(x => new { x.TenantId, x.PurposeId });
        });
    }
}
