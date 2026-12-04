using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Governance.Domain;

/// <summary>Periodic access certification for one application or group.</summary>
public sealed class AccessReviewCampaign : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public required string Name { get; set; }
    public Guid? ApplicationId { get; set; }
    public Guid? GroupId { get; set; }
    public Guid ReviewerId { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset DueAt { get; set; }
    public ReviewCampaignStatusDomain Status { get; set; } = ReviewCampaignStatusDomain.Open;
    /// <summary>Revoke entitlements that were not certified by the time the campaign is closed.</summary>
    public bool RevokeUndecided { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
    public List<AccessReviewItem> Items { get; set; } = [];
}
