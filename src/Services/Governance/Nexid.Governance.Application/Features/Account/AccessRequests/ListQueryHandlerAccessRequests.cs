using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Governance.Application.Abstractions;
using Nexid.Governance.Application.Contracts;

namespace Nexid.Governance.Application.Features.Account.AccessRequests;

/// <summary>Handles <see cref="ListQueryAccessRequests"/> (GET <c>/api/account/access-requests</c>: List my access requests).</summary>
public sealed class ListQueryHandlerAccessRequests(ICurrentUserSecurity me, [FromKeyedServices(DataSourcesCqrs.Read)] IGovernanceDbContextAbstractions db) : IQueryHandlerCqrs<ListQueryAccessRequests, List<MyAccessRequestViewContracts>>
{
    public async Task<List<MyAccessRequestViewContracts>> HandleAsync(ListQueryAccessRequests query, CancellationToken ct)
    {
        return await db.AccessRequests.AsNoTracking().Where(r => r.RequesterId == me.UserId).OrderByDescending(r => r.CreatedAt).Take(200)
                .Select(r => new MyAccessRequestViewContracts(r.Id, r.Status, r.Justification, r.DurationDays, r.CreatedAt, r.DecidedAt, r.DecisionComment, r.TargetLabel))
                .ToListAsync(ct);
    }
}
