using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Groups.Application.Abstractions;
using Nexid.Authz.Groups.Application.Contracts;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Groups.Application.Features.Members;

/// <summary>
/// Direct members, or with <c>transitive=true</c> also the members of nested groups (walked down, depth 32), each with the
/// path that makes it a member. Dynamic groups have no enumerable members.
/// </summary>
public sealed class ListMembersQueryHandlerMembers([FromKeyedServices(DataSourcesCqrs.Read)] IGroupsDbContextAbstractions db, TimeProvider time)
    : IQueryHandlerCqrs<ListMembersQueryMembers, PageContracts<MemberViewContracts>>
{
    public async Task<PageContracts<MemberViewContracts>> HandleAsync(ListMembersQueryMembers query, CancellationToken ct)
    {
        if (!await db.Groups.AnyAsync(g => g.Name == query.Group, ct)) throw new NotFoundExceptionDomain($"group:{query.Group}");
        var limit = Math.Clamp(query.Limit <= 0 ? 100 : query.Limit, 1, 1000);
        var offset = OffsetCursorContracts.Decode(query.Cursor);
        var now = time.GetUtcNow();

        if (!query.Transitive)
        {
            var rows = await db.Memberships.AsNoTracking().Where(m => m.Group == query.Group).OrderBy(m => m.Member).Skip(offset).Take(limit + 1).ToListAsync(ct);
            var page = rows.Take(limit).Select(m => new MemberViewContracts(m.Member, m.ExpiresAt, m.AddedBy, m.AddedAt, m.IsActive(now))).ToList();
            return new PageContracts<MemberViewContracts>(page, OffsetCursorContracts.Next(offset, page.Count, rows.Count > limit));
        }

        var result = new Dictionary<string, MemberViewContracts>(StringComparer.Ordinal);
        var queue = new Queue<(string Group, List<string> Path)>();
        queue.Enqueue((query.Group, [query.Group]));
        var visited = new HashSet<string>(StringComparer.Ordinal);
        while (queue.TryDequeue(out var current) && result.Count < 50_000)
        {
            if (!visited.Add(current.Group) || current.Path.Count > 32) continue;
            var members = await db.Memberships.AsNoTracking().Where(m => m.Group == current.Group).ToListAsync(ct);
            foreach (var m in members.Where(m => m.IsActive(now)))
            {
                if (m.Member.StartsWith("group:", StringComparison.Ordinal)) queue.Enqueue((m.Member[6..], [.. current.Path, m.Member[6..]]));
                else result.TryAdd(m.Member, new MemberViewContracts(m.Member, m.ExpiresAt, m.AddedBy, m.AddedAt, true, [m.Member, .. current.Path.AsEnumerable().Reverse()]));
            }
        }
        var ordered = result.Values.OrderBy(v => v.Member, StringComparer.Ordinal).Skip(offset).Take(limit + 1).ToList();
        var pageT = ordered.Take(limit).ToList();
        return new PageContracts<MemberViewContracts>(pageT, OffsetCursorContracts.Next(offset, pageT.Count, ordered.Count > limit));
    }
}
