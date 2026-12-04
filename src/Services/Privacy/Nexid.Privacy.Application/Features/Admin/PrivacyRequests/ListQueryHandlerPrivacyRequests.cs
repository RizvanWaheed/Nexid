using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Abstractions;
using Nexid.Privacy.Application.Contracts;
using Nexid.Auth.SharedKernel;

namespace Nexid.Privacy.Application.Features.Admin.PrivacyRequests;

/// <summary>Handles <see cref="ListQueryPrivacyRequests"/> (GET <c>/api/admin/privacy/requests</c>: List privacy requests).</summary>
public sealed class ListQueryHandlerPrivacyRequests([FromKeyedServices(DataSourcesCqrs.Read)] IPrivacyDbContextAbstractions db, TimeProvider time) : IQueryHandlerCqrs<ListQueryPrivacyRequests, IEnumerable<DsarListItemContracts>>
{
    public async Task<IEnumerable<DsarListItemContracts>> HandleAsync(ListQueryPrivacyRequests query, CancellationToken ct)
    {
        var status = query.Status;
        var now = time.GetUtcNow();
        var q = db.Requests.AsNoTracking();
        if (status is not null) q = q.Where(r => r.Status == status);
        var rows = await q.OrderBy(r => r.Status).ThenBy(r => r.DueAt).Take(1000).ToListAsync(ct);
        return rows.Select(r => new DsarListItemContracts(r.Id, r.UserId, r.SubjectEmail, r.Type, r.Status, r.Channel, r.ReceivedAt, r.DueAt, r.CompletedAt,
            r.Status is DsarStatusDomain.Received or DsarStatusDomain.InProgress && r.DueAt < now, (int)Math.Ceiling((r.DueAt - now).TotalDays)));
    }
}
