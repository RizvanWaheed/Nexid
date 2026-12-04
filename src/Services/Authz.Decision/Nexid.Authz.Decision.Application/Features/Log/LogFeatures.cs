using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Decision.Application.Abstractions;
using Nexid.Authz.Decision.Application.Contracts;

namespace Nexid.Authz.Decision.Application.Features.Log;

/// <summary>GET <c>/v1/decision/decisions?subject=&amp;resource=&amp;action=&amp;allowed=&amp;from=&amp;to=&amp;cursor=&amp;limit=</c>: newest first.</summary>
public sealed record ListDecisionsQueryLog(DecisionLogFilterContracts Filter, string? Cursor, int Limit) : IQueryCqrs<PageContracts<DecisionRecordViewContracts>>;

/// <summary>GET <c>/v1/decision/decisions/{id}</c>.</summary>
public sealed record GetDecisionQueryLog(Guid Id) : IQueryCqrs<DecisionRecordViewContracts?>;

public sealed class ListDecisionsQueryHandlerLog([FromKeyedServices(DataSourcesCqrs.Read)] IDecisionDbContextAbstractions db) : IQueryHandlerCqrs<ListDecisionsQueryLog, PageContracts<DecisionRecordViewContracts>>
{
    public async Task<PageContracts<DecisionRecordViewContracts>> HandleAsync(ListDecisionsQueryLog query, CancellationToken ct)
    {
        var f = query.Filter;
        var limit = Math.Clamp(query.Limit <= 0 ? 50 : query.Limit, 1, 500);
        var offset = OffsetCursorContracts.Decode(query.Cursor);
        var q = db.Records.AsNoTracking();
        if (f.Subject is { Length: > 0 } s) q = q.Where(r => r.Subject == s);
        if (f.Resource is { Length: > 0 } res)
        {
            // "document:*" lists every resource of a type.
            var typePrefix = res.EndsWith(":*", StringComparison.Ordinal) ? res[..^1] : null;
            q = typePrefix is not null ? q.Where(r => r.Resource.StartsWith(typePrefix)) : q.Where(r => r.Resource == res);
        }
        if (f.Action is { Length: > 0 } a) q = q.Where(r => r.Action == a);
        if (f.Allowed is bool allowed) q = q.Where(r => r.Allowed == allowed);
        if (f.From is { } from) q = q.Where(r => r.At >= from);
        if (f.To is { } to) q = q.Where(r => r.At < to);
        var rows = await q.OrderByDescending(r => r.At).ThenByDescending(r => r.Id).Skip(offset).Take(limit + 1).ToListAsync(ct);
        var page = rows.Take(limit).Select(DecisionRecordViewContracts.From).ToList();
        return new PageContracts<DecisionRecordViewContracts>(page, OffsetCursorContracts.Next(offset, page.Count, rows.Count > limit));
    }
}

public sealed class GetDecisionQueryHandlerLog([FromKeyedServices(DataSourcesCqrs.Read)] IDecisionDbContextAbstractions db) : IQueryHandlerCqrs<GetDecisionQueryLog, DecisionRecordViewContracts?>
{
    public async Task<DecisionRecordViewContracts?> HandleAsync(GetDecisionQueryLog query, CancellationToken ct) =>
        await db.Records.AsNoTracking().FirstOrDefaultAsync(r => r.Id == query.Id, ct) is { } r ? DecisionRecordViewContracts.From(r) : null;
}
