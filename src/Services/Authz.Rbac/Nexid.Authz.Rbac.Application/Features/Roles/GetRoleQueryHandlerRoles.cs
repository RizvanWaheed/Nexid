using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Authz.Rbac.Application.Abstractions;
using Nexid.Authz.Rbac.Application.Contracts;

namespace Nexid.Authz.Rbac.Application.Features.Roles;

public sealed class GetRoleQueryHandlerRoles([FromKeyedServices(DataSourcesCqrs.Read)] IRbacDbContextAbstractions db) : IQueryHandlerCqrs<GetRoleQueryRoles, RoleViewContracts?>
{
    public async Task<RoleViewContracts?> HandleAsync(GetRoleQueryRoles query, CancellationToken ct)
    {
        var role = await db.Roles.AsNoTracking().SingleOrDefaultAsync(r => r.Name == query.Name, ct);
        if (role is null) return null;
        var count = await db.Assignments.CountAsync(a => a.Role == role.Name, ct);
        return ListRolesQueryHandlerRoles.View(role, count);
    }
}
