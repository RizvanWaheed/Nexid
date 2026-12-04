using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Persistence;
using Nexid.Auth.Tenancy;
using Nexid.Governance.Application.Abstractions;
using Nexid.Governance.Domain;

namespace Nexid.Governance.Infrastructure.Persistence;

public sealed class GovernanceDbContextPersistence(DbContextOptions<GovernanceDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), IGovernanceDbContextAbstractions
{
    public const string SchemaName = "governance";
    public override string Schema => SchemaName;

    public DbSet<AccessRequest> AccessRequests => Set<AccessRequest>();
    public DbSet<AccessReviewCampaign> Campaigns => Set<AccessReviewCampaign>();
    public DbSet<AccessReviewItem> ReviewItems => Set<AccessReviewItem>();

    protected override void ConfigureModel(ModelBuilder b)
    {
        b.Entity<AccessRequest>(e =>
        {
            e.Property(x => x.TargetLabel).HasMaxLength(512);
            e.Property(x => x.Justification).HasMaxLength(2000);
            e.HasIndex(x => new { x.TenantId, x.Status });
            e.HasIndex(x => new { x.TenantId, x.BeneficiaryId });
            e.HasIndex(x => new { x.TenantId, x.ApproverUserId, x.Status });
        });
        b.Entity<AccessReviewCampaign>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(256);
            e.HasMany(x => x.Items).WithOne(x => x.Campaign).HasForeignKey(x => x.CampaignId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.TenantId, x.Status });
        });
        b.Entity<AccessReviewItem>(e =>
        {
            e.Property(x => x.EntitlementLabel).HasMaxLength(512);
            e.HasIndex(x => new { x.TenantId, x.UserId });
        });
    }
}
