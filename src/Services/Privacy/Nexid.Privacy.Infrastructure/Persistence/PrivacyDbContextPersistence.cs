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

    protected override void ConfigureModel(ModelBuilder b)
    {
        b.Entity<DataSubjectRequest>(e =>
        {
            e.Property(x => x.SubjectEmail).HasMaxLength(256);
            e.Property(x => x.Channel).HasMaxLength(32);
            e.HasIndex(x => new { x.TenantId, x.Status, x.DueAt });
            e.HasIndex(x => new { x.TenantId, x.UserId });
        });
    }
}
