using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Groups.Application.Abstractions;
using Nexid.Authz.Groups.Application.Contracts;

namespace Nexid.Authz.Groups.Application.Features.Groups;

public sealed class ListGroupsQueryHandlerGroups([FromKeyedServices(DataSourcesCqrs.Read)] IGroupsDbContextAbstractions db) : IQueryHandlerCqrs<ListGroupsQueryGroups, PageContracts<GroupViewContracts>>
{
    public async Task<PageContracts<GroupViewContracts>> HandleAsync(ListGroupsQueryGroups query, CancellationToken ct)
    {
        var limit = Math.Clamp(query.Limit <= 0 ? 100 : query.Limit, 1, 500);
        var offset = OffsetCursorContracts.Decode(query.Cursor);
        var q = db.Groups.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim().ToLowerInvariant();
            q = q.Where(g => g.Name.Contains(s) || (g.DisplayName != null && g.DisplayName.ToLower().Contains(s)));
        }
        var rows = await q.OrderBy(g => g.Name).Skip(offset).Take(limit + 1).ToListAsync(ct);
        var names = rows.Select(r => r.Name).ToList();
        var counts = await db.Memberships.Where(m => names.Contains(m.Group)).GroupBy(m => m.Group)
            .Select(x => new { x.Key, Count = x.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
        var page = rows.Take(limit).Select(g => GetGroupQueryHandlerGroups.View(g, counts.GetValueOrDefault(g.Name))).ToList();
        return new PageContracts<GroupViewContracts>(page, OffsetCursorContracts.Next(offset, page.Count, rows.Count > limit));
    }
}
