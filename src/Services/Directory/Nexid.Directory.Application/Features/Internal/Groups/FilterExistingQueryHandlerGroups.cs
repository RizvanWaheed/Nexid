using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;

namespace Nexid.Directory.Application.Features.Internal.Groups;

/// <summary>Handles <see cref="FilterExistingQueryGroups"/> (POST <c>/internal/groups/existing</c>: Filter existing group ids).</summary>
public sealed class FilterExistingQueryHandlerGroups([FromKeyedServices(DataSourcesCqrs.Read)] IDirectoryDbContextAbstractions db) : IQueryHandlerCqrs<FilterExistingQueryGroups, List<Guid>>
{
    public async Task<List<Guid>> HandleAsync(FilterExistingQueryGroups query, CancellationToken ct)
    {
        var request = query.Request;
        return await db.Groups.AsNoTracking().Where(x => request.GroupIds.Contains(x.Id)).Select(x => x.Id).ToListAsync(ct);
    }
}
