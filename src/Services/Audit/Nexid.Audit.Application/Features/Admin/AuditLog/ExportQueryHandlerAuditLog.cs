using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Audit.Application.Abstractions;
using Nexid.Audit.Application.Contracts;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using static Nexid.Audit.Application.Features.Admin.AdminAuditSupportAdmin;

namespace Nexid.Audit.Application.Features.Admin.AuditLog;

/// <summary>Handles <see cref="ExportQueryAuditLog"/> (GET <c>/api/admin/audit/export</c>: Export the audit log).</summary>
public sealed class ExportQueryHandlerAuditLog([FromKeyedServices(DataSourcesCqrs.Read)] IAuditDbContextAbstractions db, IAuditPublisherAuditing audit) : IQueryHandlerCqrs<ExportQueryAuditLog, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(ExportQueryAuditLog query, CancellationToken ct)
    {
        var type = query.Type;
        var actor = query.Actor;
        var target = query.Target;
        var outcome = query.Outcome;
        var from = query.From;
        var to = query.To;
        var search = query.Search;
        var rows = await Filter(db, type, actor, target, outcome, from, to, search).OrderBy(e => e.Sequence).Take(100_000)
            .Select(e => new AuditRowContracts(e.Sequence, e.Timestamp, e.Service, e.EventType, e.Outcome, e.ActorType, e.ActorId, e.ActorDisplay, e.TargetType, e.TargetId,
                e.IpAddress, e.Data, e.Hash))
            .ToListAsync(ct);
        await audit.RecordAsync(new AuditEntryAuditing("admin.audit.exported") { Data = new { rows = rows.Count, type, from, to } }, ct);
        return OutcomeCqrs.Csv(rows, $"audit-{DateTime.UtcNow:yyyyMMdd-HHmm}.csv");
    }
}
