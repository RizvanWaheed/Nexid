using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Governance.Application.Abstractions;
using Nexid.Governance.Application.Contracts;
using Nexid.Governance.Application.Services;
using Nexid.Auth.SharedKernel;

namespace Nexid.Governance.Application.Features.Account.Reviews;

/// <summary>Handles <see cref="ListQueryReviews"/> (GET <c>/api/account/reviews</c>: List review items assigned to me).</summary>
public sealed class ListQueryHandlerReviews(ICurrentUserSecurity me, [FromKeyedServices(DataSourcesCqrs.Read)] IGovernanceDbContextAbstractions db, IDirectoryClientClientContracts directory) : IQueryHandlerCqrs<ListQueryReviews, IEnumerable<MyReviewItemViewContracts>>
{
    public async Task<IEnumerable<MyReviewItemViewContracts>> HandleAsync(ListQueryReviews query, CancellationToken ct)
    {
        var userId = me.UserId;
        var items = await db.ReviewItems.AsNoTracking().Include(i => i.Campaign)
            .Where(i => i.Campaign!.ReviewerId == userId && i.Campaign.Status == ReviewCampaignStatusDomain.Open).Take(5000).ToListAsync(ct);
        var people = await directory.ResolveAsync(items.Select(i => i.UserId), ct);
        return items.Select(i => new MyReviewItemViewContracts(i.Id, i.EntitlementLabel, i.Decision, i.Comment, i.Campaign!.Name, i.Campaign.DueAt, people(i.UserId)))
            .OrderBy(i => i.User.UserName);
    }
}
