using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.AppRegistry.Application.Abstractions;
using Nexid.AppRegistry.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Admin.Apps;

/// <summary>Handles <see cref="ListQueryApps"/> (GET <c>/api/admin/apps</c>: List applications).</summary>
public sealed class ListQueryHandlerApps([FromKeyedServices(DataSourcesCqrs.Read)] IAppRegistryDbContextAbstractions db) : IQueryHandlerCqrs<ListQueryApps, List<AppListItemContracts>>
{
    public async Task<List<AppListItemContracts>> HandleAsync(ListQueryApps query, CancellationToken ct)
    {
        return await db.Apps.AsNoTracking().OrderBy(a => a.DisplayName)
                .Select(a => new AppListItemContracts(a.Id, a.DisplayName, a.Protocol, a.ProtocolKey, a.MfaPolicy, a.AllowedLoginMethods, a.RequireAssignment, a.Enabled,
                    a.IsReferenceApp, a.CreatedAt))
                .ToListAsync(ct);
    }
}
