using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Governance.Application.Abstractions;
using Nexid.Governance.Application.Contracts;
using Nexid.Governance.Application.Services;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Governance.Application.Features.Admin.Reviews;

/// <summary>Handles <see cref="GetByIdQueryReviews"/> (GET <c>/api/admin/reviews/{id:guid}</c>: Get access review campaign).</summary>
public sealed class GetByIdQueryHandlerReviews([FromKeyedServices(DataSourcesCqrs.Read)] IGovernanceDbContextAbstractions db, IDirectoryClientClientContracts directory) : IQueryHandlerCqrs<GetByIdQueryReviews, CampaignDetailViewContracts>
{
    public async Task<CampaignDetailViewContracts> HandleAsync(GetByIdQueryReviews query, CancellationToken ct)
    {
        var id = query.Id;
        var c = await db.Campaigns.AsNoTracking().Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundExceptionDomain("Campaign");
        var people = await directory.ResolveAsync(c.Items.Select(i => i.UserId), ct);
        var items = c.Items.Select(i => new CampaignItemViewContracts(i.Id, i.EntitlementLabel, i.Decision, i.DecidedAt, i.Comment, people(i.UserId)))
            .OrderBy(i => i.User.UserName).ToList();
        return new CampaignDetailViewContracts(c.Id, c.Name, c.ApplicationId, c.GroupId, c.ReviewerId, c.DueAt, c.Status, c.RevokeUndecided, c.ClosedAt, items);
    }
}
