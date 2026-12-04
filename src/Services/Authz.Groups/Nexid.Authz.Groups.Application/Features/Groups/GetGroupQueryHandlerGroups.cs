using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Authz.Groups.Application.Abstractions;
using Nexid.Authz.Groups.Application.Contracts;
using Nexid.Authz.Groups.Domain;

namespace Nexid.Authz.Groups.Application.Features.Groups;

public sealed class GetGroupQueryHandlerGroups([FromKeyedServices(DataSourcesCqrs.Read)] IGroupsDbContextAbstractions db) : IQueryHandlerCqrs<GetGroupQueryGroups, GroupViewContracts?>
{
    public async Task<GroupViewContracts?> HandleAsync(GetGroupQueryGroups query, CancellationToken ct)
    {
        var g = await db.Groups.AsNoTracking().SingleOrDefaultAsync(x => x.Name == query.Name, ct);
        return g is null ? null : View(g, await db.Memberships.CountAsync(m => m.Group == g.Name, ct));
    }

    internal static GroupViewContracts View(Group g, int members) =>
        new(g.Name, g.DisplayName, g.Description, g.Kind, g.Rule, g.Source, g.ExternalId, members, g.CreatedAt, g.UpdatedAt);
}
