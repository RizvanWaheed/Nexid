using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Audit.Application.Abstractions;
using Nexid.Common.Cqrs;

namespace Nexid.Audit.Application.Features.Admin.AuditLog;

/// <summary>Handles <see cref="GetEventTypesQueryAuditLog"/> (GET <c>/api/admin/audit/event-types</c>: List event types).</summary>
public sealed class GetEventTypesQueryHandlerAuditLog([FromKeyedServices(DataSourcesCqrs.Read)] IAuditDbContextAbstractions db) : IQueryHandlerCqrs<GetEventTypesQueryAuditLog, List<string>>
{
    public async Task<List<string>> HandleAsync(GetEventTypesQueryAuditLog query, CancellationToken ct)
    {
        return await db.AuditEvents.AsNoTracking().Select(e => e.EventType).Distinct().OrderBy(t => t).ToListAsync(ct);
    }
}
