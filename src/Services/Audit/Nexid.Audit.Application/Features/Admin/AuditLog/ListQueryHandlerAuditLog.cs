using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Audit.Application.Abstractions;
using Nexid.Audit.Application.Contracts;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using static Nexid.Audit.Application.Features.Admin.AdminAuditSupportAdmin;

namespace Nexid.Audit.Application.Features.Admin.AuditLog;

/// <summary>Handles <see cref="ListQueryAuditLog"/> (GET <c>/api/admin/audit</c>: Search the audit log).</summary>
public sealed class ListQueryHandlerAuditLog([FromKeyedServices(DataSourcesCqrs.Read)] IAuditDbContextAbstractions db) : IQueryHandlerCqrs<ListQueryAuditLog, PagedContracts<AuditRowContracts>>
{
    public async Task<PagedContracts<AuditRowContracts>> HandleAsync(ListQueryAuditLog query, CancellationToken ct)
    {
        var type = query.Type;
        var actor = query.Actor;
        var target = query.Target;
        var outcome = query.Outcome;
        var from = query.From;
        var to = query.To;
        var search = query.Search;
        var page = query.Page;
        var pageSize = query.PageSize;
        var size = Math.Clamp(pageSize ?? 50, 1, 500);
        var p = Math.Max(1, page ?? 1);
        var q = Filter(db, type, actor, target, outcome, from, to, search);
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(e => e.Sequence).Skip((p - 1) * size).Take(size)
            .Select(e => new AuditRowContracts(e.Sequence, e.Timestamp, e.Service, e.EventType, e.Outcome, e.ActorType, e.ActorId, e.ActorDisplay, e.TargetType, e.TargetId,
                e.IpAddress, e.Data, e.Hash))
            .ToListAsync(ct);
        return new PagedContracts<AuditRowContracts>(items, total, p, size);
    }
}
