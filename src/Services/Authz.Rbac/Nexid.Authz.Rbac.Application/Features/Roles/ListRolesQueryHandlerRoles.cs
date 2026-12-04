using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Authz.Rbac.Application.Abstractions;
using Nexid.Authz.Rbac.Application.Contracts;
using Nexid.Authz.Rbac.Domain;

namespace Nexid.Authz.Rbac.Application.Features.Roles;

public sealed class ListRolesQueryHandlerRoles([FromKeyedServices(DataSourcesCqrs.Read)] IRbacDbContextAbstractions db) : IQueryHandlerCqrs<ListRolesQueryRoles, IReadOnlyList<RoleViewContracts>>
{
    public async Task<IReadOnlyList<RoleViewContracts>> HandleAsync(ListRolesQueryRoles query, CancellationToken ct)
    {
        var roles = await db.Roles.AsNoTracking().OrderBy(r => r.Name).ToListAsync(ct);
        var counts = await db.Assignments.GroupBy(a => a.Role).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
        IEnumerable<Role> result = roles;
        if (!string.IsNullOrWhiteSpace(query.Search))
            result = result.Where(r => r.Name.Contains(query.Search, StringComparison.OrdinalIgnoreCase)
                                       || (r.DisplayName ?? "").Contains(query.Search, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(query.Permission) && query.Permission.Split(':') is [var type, var action])
        {
            var graph = new RoleGraph(roles, 0);
            result = result.Where(r => graph.Closure(r.Name).Any(n => graph.Find(n)!.Permissions.Any(p => PermissionPattern.Matches(p, type, action))));
        }
        return result.Select(r => View(r, counts.GetValueOrDefault(r.Name))).ToList();
    }

    internal static RoleViewContracts View(Role r, int assignments) =>
        new(r.Name, r.DisplayName, r.Description, r.Permissions, r.Inherits, r.AssignableScope, r.CreatedAt, r.UpdatedAt, assignments);
}
