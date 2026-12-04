using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Authz.Groups.Application.Abstractions;
using Nexid.Authz.Groups.Application.Contracts;
using Nexid.Authz.Groups.Domain;

namespace Nexid.Authz.Groups.Application.Features.Grants;

public sealed class ListGrantsQueryHandlerGrants([FromKeyedServices(DataSourcesCqrs.Read)] IGroupsDbContextAbstractions db, TimeProvider time)
    : IQueryHandlerCqrs<ListGrantsQueryGrants, IReadOnlyList<GrantViewContracts>>
{
    public async Task<IReadOnlyList<GrantViewContracts>> HandleAsync(ListGrantsQueryGrants query, CancellationToken ct)
    {
        var q = db.Grants.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Group)) q = q.Where(g => g.Group == query.Group);
        var rows = await q.OrderBy(g => g.Group).ThenBy(g => g.Permission).Take(5000).ToListAsync(ct);
        if (!string.IsNullOrWhiteSpace(query.Permission) && query.Permission.Split(':') is [var type, var action])
            rows = rows.Where(g => GroupGraph.PermissionMatches(g.Permission, type, action)).ToList();
        var now = time.GetUtcNow();
        return rows.Select(g => new GrantViewContracts(g.Id, g.Group, g.Permission, g.Scope, g.Effect, g.ExpiresAt, g.Reason, g.CreatedBy, g.CreatedAt, g.IsActive(now))).ToList();
    }
}
