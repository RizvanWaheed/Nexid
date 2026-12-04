using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Governance.Domain;

public sealed class AccessReviewItem : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid CampaignId { get; set; }
    public AccessReviewCampaign? Campaign { get; set; }
    public Guid UserId { get; set; }
    public Guid? RoleAssignmentId { get; set; }
    public Guid? GroupId { get; set; }
    public required string EntitlementLabel { get; set; }
    public ReviewDecisionDomain Decision { get; set; } = ReviewDecisionDomain.Pending;
    public DateTimeOffset? DecidedAt { get; set; }
    public string? Comment { get; set; }
}
