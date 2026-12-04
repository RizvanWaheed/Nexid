using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Authz.Rbac.Application.Abstractions;
using Nexid.Authz.Rbac.Application.Contracts;

namespace Nexid.Authz.Rbac.Application.Features.Sod;

public sealed class ListSodQueryHandlerSod([FromKeyedServices(DataSourcesCqrs.Read)] IRbacDbContextAbstractions db) : IQueryHandlerCqrs<ListSodQuerySod, IReadOnlyList<SodViewContracts>>
{
    public async Task<IReadOnlyList<SodViewContracts>> HandleAsync(ListSodQuerySod query, CancellationToken ct) =>
        (await db.SodConstraints.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct))
        .Select(c => new SodViewContracts(c.Id, c.Name, c.Description, c.Roles, c.MaxRoles, c.CreatedAt)).ToList();
}
