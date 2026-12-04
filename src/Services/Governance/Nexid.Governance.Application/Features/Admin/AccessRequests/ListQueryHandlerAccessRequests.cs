using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Governance.Application.Abstractions;
using Nexid.Governance.Application.Contracts;
using Nexid.Governance.Application.Services;

namespace Nexid.Governance.Application.Features.Admin.AccessRequests;

/// <summary>Handles <see cref="ListQueryAccessRequests"/> (GET <c>/api/admin/access-requests</c>: List access requests).</summary>
public sealed class ListQueryHandlerAccessRequests([FromKeyedServices(DataSourcesCqrs.Read)] IGovernanceDbContextAbstractions db, IDirectoryClientClientContracts directory) : IQueryHandlerCqrs<ListQueryAccessRequests, IEnumerable<AdminAccessRequestViewContracts>>
{
    public async Task<IEnumerable<AdminAccessRequestViewContracts>> HandleAsync(ListQueryAccessRequests query, CancellationToken ct)
    {
        var status = query.Status;
        var q = db.AccessRequests.AsNoTracking();
        if (status is not null) q = q.Where(r => r.Status == status);
        var rows = await q.OrderByDescending(r => r.CreatedAt).Take(500).ToListAsync(ct);
        var people = await directory.ResolveAsync(rows.Select(r => r.BeneficiaryId), ct);
        return rows.Select(r => new AdminAccessRequestViewContracts(r.Id, r.Status, r.Justification, r.DurationDays, r.CreatedAt, r.DecidedAt, r.DecidedBy,
            r.DecisionComment, people(r.BeneficiaryId), r.TargetLabel, r.Privileged));
    }
}
