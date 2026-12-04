using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Governance.Application.Abstractions;
using Nexid.Governance.Application.Contracts;
using Nexid.Governance.Application.Services;
using Nexid.Auth.SharedKernel;

namespace Nexid.Governance.Application.Features.Admin.Reviews;

/// <summary>Handles <see cref="ListQueryReviews"/> (GET <c>/api/admin/reviews</c>: List access review campaigns).</summary>
public sealed class ListQueryHandlerReviews([FromKeyedServices(DataSourcesCqrs.Read)] IGovernanceDbContextAbstractions db, IDirectoryClientClientContracts directory) : IQueryHandlerCqrs<ListQueryReviews, IEnumerable<CampaignListItemContracts>>
{
    public async Task<IEnumerable<CampaignListItemContracts>> HandleAsync(ListQueryReviews query, CancellationToken ct)
    {
        var campaigns = await db.Campaigns.AsNoTracking().OrderByDescending(c => c.CreatedAt)
            .Select(c => new
            {
                c.Id, c.Name, c.ApplicationId, c.GroupId, c.ReviewerId, c.DueAt, c.Status, c.RevokeUndecided, c.CreatedAt, c.ClosedAt,
                Total = c.Items.Count,
                Decided = c.Items.Count(i => i.Decision != ReviewDecisionDomain.Pending),
                Revoked = c.Items.Count(i => i.Decision == ReviewDecisionDomain.Revoke),
            }).ToListAsync(ct);
        var people = await directory.ResolveAsync(campaigns.Select(c => c.ReviewerId), ct);
        return campaigns.Select(c => new CampaignListItemContracts(c.Id, c.Name, c.ApplicationId, c.GroupId, c.ReviewerId, c.DueAt, c.Status, c.RevokeUndecided,
            c.CreatedAt, c.ClosedAt, people(c.ReviewerId).DisplayName, c.Total, c.Decided, c.Revoked));
    }
}
