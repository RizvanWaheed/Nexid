using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Governance.Application.Abstractions;
using Nexid.Governance.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Governance.Application.Services;

/// <summary>Access certification campaigns (periodic reviews of who has access to an app or group).</summary>
public sealed class AccessReviewService(IGovernanceDbContextAbstractions db, IDirectoryClientClientContracts directory, IAuditPublisherAuditing audit, TimeProvider time, ILogger<AccessReviewService> logger)
{
    public async Task<AccessReviewCampaign> CreateAsync(string name, Guid? applicationId, Guid? groupId, Guid reviewerId, DateTimeOffset dueAt, bool revokeUndecided,
        Guid createdBy, CancellationToken ct = default)
    {
        if ((applicationId is null) == (groupId is null)) throw new DomainValidationExceptionDomain("Scope a campaign to exactly one application or one group.");
        if (await directory.GetUserAsync(reviewerId, ct) is not { Status: UserStatusDomain.Active }) throw new DomainValidationExceptionDomain("The reviewer must be an active user.");

        var campaign = new AccessReviewCampaign
        {
            Name = name.Trim(), ApplicationId = applicationId, GroupId = groupId, ReviewerId = reviewerId, CreatedBy = createdBy,
            CreatedAt = time.GetUtcNow(), DueAt = dueAt, RevokeUndecided = revokeUndecided,
        };
        var source = await directory.GetReviewSourceAsync(applicationId, groupId, ct);
        campaign.Items.AddRange(source.Select(s => new AccessReviewItem
        {
            UserId = s.UserId, RoleAssignmentId = s.RoleAssignmentId, GroupId = s.GroupId, EntitlementLabel = s.Label,
        }));

        db.Campaigns.Add(campaign);
        audit.Enqueue(new AuditEntryAuditing("governance.review.created")
        {
            TargetType = "access_review", TargetId = campaign.Id.ToString(),
            Data = new { name = campaign.Name, applicationId, groupId, reviewerId, items = campaign.Items.Count },
        });
        await db.SaveChangesAsync(ct);
        return campaign;
    }

    public async Task DecideAsync(Guid itemId, Guid reviewerId, bool isTenantAdmin, ReviewDecisionDomain decision, string? comment, CancellationToken ct = default)
    {
        if (decision == ReviewDecisionDomain.Pending) throw new DomainValidationExceptionDomain("Choose keep or revoke.");
        var item = await db.ReviewItems.Include(i => i.Campaign).FirstOrDefaultAsync(i => i.Id == itemId, ct) ?? throw new NotFoundExceptionDomain("Review item");
        if (item.Campaign!.Status != ReviewCampaignStatusDomain.Open) throw new ConflictExceptionDomain("The campaign is closed.");
        if (!isTenantAdmin && item.Campaign.ReviewerId != reviewerId) throw new ForbiddenExceptionDomain("You are not the reviewer of this campaign.");
        if (item.UserId == reviewerId) throw new ForbiddenExceptionDomain("Reviewers cannot certify their own access.");

        item.Decision = decision;
        item.DecidedAt = time.GetUtcNow();
        item.Comment = comment;
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Closes the campaign and removes (in the Directory) every entitlement marked "revoke", plus undecided ones if configured.</summary>
    public async Task<int> CloseAsync(Guid campaignId, CancellationToken ct = default)
    {
        var campaign = await db.Campaigns.Include(c => c.Items).FirstOrDefaultAsync(c => c.Id == campaignId, ct) ?? throw new NotFoundExceptionDomain("Campaign");
        if (campaign.Status == ReviewCampaignStatusDomain.Closed) throw new ConflictExceptionDomain("The campaign is already closed.");

        var toRevoke = campaign.Items.Where(i => i.Decision == ReviewDecisionDomain.Revoke || (campaign.RevokeUndecided && i.Decision == ReviewDecisionDomain.Pending)).ToList();
        var failures = 0;
        foreach (var item in toRevoke)
        {
            try
            {
                await directory.RevokeAsync(new RevokeEntitlementRequestContracts(item.UserId, item.RoleAssignmentId, item.GroupId), ct);
            }
            catch (RemoteServiceExceptionDomain ex)
            {
                failures++;
                logger.LogWarning(ex, "Review {Campaign}: revocation of item {Item} failed", campaign.Id, item.Id);
            }
        }
        // Revocation is idempotent in the Directory; a failed close can be retried safely.
        if (failures > 0) throw new ConflictExceptionDomain($"{failures} revocation(s) failed; retry closing the campaign.");

        campaign.Status = ReviewCampaignStatusDomain.Closed;
        campaign.ClosedAt = time.GetUtcNow();
        audit.Enqueue(new AuditEntryAuditing("governance.review.closed")
        {
            TargetType = "access_review", TargetId = campaign.Id.ToString(),
            Data = new
            {
                kept = campaign.Items.Count(i => i.Decision == ReviewDecisionDomain.Keep),
                revoked = toRevoke.Count,
                undecided = campaign.Items.Count(i => i.Decision == ReviewDecisionDomain.Pending),
            },
        });
        await db.SaveChangesAsync(ct);
        return toRevoke.Count;
    }
}
