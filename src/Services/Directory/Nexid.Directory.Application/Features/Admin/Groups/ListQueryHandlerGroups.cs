using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Application.Contracts;

namespace Nexid.Directory.Application.Features.Admin.Groups;

/// <summary>Handles <see cref="ListQueryGroups"/> (GET <c>/api/admin/groups</c>: List groups).</summary>
public sealed class ListQueryHandlerGroups([FromKeyedServices(DataSourcesCqrs.Read)] IDirectoryDbContextAbstractions db) : IQueryHandlerCqrs<ListQueryGroups, List<GroupListItemContracts>>
{
    public async Task<List<GroupListItemContracts>> HandleAsync(ListQueryGroups query, CancellationToken ct)
    {
        var search = query.Search;
        var q = db.Groups.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search)) q = q.Where(x => EF.Functions.Like(x.Name.ToLower(), ($"%{search.Trim()}%").ToLower()));
        return await q.OrderBy(x => x.Name)
            .Select(x => new GroupListItemContracts(x.Id, x.Name, x.Description, x.Source, x.Requestable, x.OwnerUserId, x.Members.Count, x.CreatedAt))
            .Take(1000).ToListAsync(ct);
    }
}
