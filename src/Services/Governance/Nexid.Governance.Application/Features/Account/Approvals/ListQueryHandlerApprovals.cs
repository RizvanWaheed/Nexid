using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Governance.Application.Abstractions;
using Nexid.Governance.Application.Contracts;
using Nexid.Governance.Application.Services;
using Nexid.Auth.SharedKernel;

namespace Nexid.Governance.Application.Features.Account.Approvals;

/// <summary>Handles <see cref="ListQueryApprovals"/> (GET <c>/api/account/approvals</c>: List approvals waiting for me).</summary>
public sealed class ListQueryHandlerApprovals(ICurrentUserSecurity me, [FromKeyedServices(DataSourcesCqrs.Read)] IGovernanceDbContextAbstractions db, IDirectoryClientClientContracts directory) : IQueryHandlerCqrs<ListQueryApprovals, IEnumerable<ApprovalViewContracts>>
{
    public async Task<IEnumerable<ApprovalViewContracts>> HandleAsync(ListQueryApprovals query, CancellationToken ct)
    {
        var userId = me.UserId;
        var pending = await db.AccessRequests.AsNoTracking()
            .Where(r => r.Status == AccessRequestStatusDomain.Pending && r.BeneficiaryId != userId && r.ApproverUserId == userId)
            .OrderBy(r => r.CreatedAt).Take(500).ToListAsync(ct);
        var people = await directory.ResolveAsync(pending.Select(r => r.BeneficiaryId), ct);
        return pending.Select(r => new ApprovalViewContracts(r.Id, r.Justification, r.DurationDays, r.CreatedAt, people(r.BeneficiaryId).DisplayName, r.TargetLabel, r.Privileged));
    }
}
