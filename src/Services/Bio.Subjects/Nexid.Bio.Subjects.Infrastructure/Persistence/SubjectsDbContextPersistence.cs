using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Persistence;
using Nexid.Auth.Tenancy;
using Nexid.Bio.Subjects.Application.Abstractions;
using Nexid.Bio.Subjects.Domain;

namespace Nexid.Bio.Subjects.Infrastructure.Persistence;

public sealed class SubjectsDbContextPersistence(DbContextOptions<SubjectsDbContextPersistence> options, ITenantContextTenancy tenant)
    : ServiceDbContextPersistence(options, tenant), ISubjectsDbContextAbstractions
{
    public const string SchemaName = "bio_subjects";
    public override string Schema => SchemaName;

    public DbSet<BiometricSubject> Subjects => Set<BiometricSubject>();

    protected override void ConfigureModel(ModelBuilder b) =>
        b.Entity<BiometricSubject>(e =>
        {
            e.ToTable("subjects");
            e.HasKey(x => x.Id);
            e.Property(x => x.ExternalId).HasMaxLength(BiometricSubject.ExternalIdMaxLength);
            e.Property(x => x.DisplayName).HasMaxLength(BiometricSubject.DisplayNameMaxLength);
            e.HasIndex(x => new { x.TenantId, x.ExternalId }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.UserId }); // one subject per user is enforced by the handlers (Oracle treats partly-NULL keys as duplicates)
            e.HasIndex(x => new { x.TenantId, x.CreatedAt });
        });
}
