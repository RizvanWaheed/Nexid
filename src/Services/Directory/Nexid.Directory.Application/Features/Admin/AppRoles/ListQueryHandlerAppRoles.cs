using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Application.Contracts;

namespace Nexid.Directory.Application.Features.Admin.AppRoles;

/// <summary>Handles <see cref="ListQueryAppRoles"/> (GET <c>/api/admin/apps/{appId:guid}/roles</c>: List roles of application).</summary>
public sealed class ListQueryHandlerAppRoles([FromKeyedServices(DataSourcesCqrs.Read)] IDirectoryDbContextAbstractions db) : IQueryHandlerCqrs<ListQueryAppRoles, List<AppRoleViewContracts>>
{
    public async Task<List<AppRoleViewContracts>> HandleAsync(ListQueryAppRoles query, CancellationToken ct)
    {
        var appId = query.AppId;
        return await db.AppRoles.AsNoTracking().Where(r => r.ApplicationId == appId).OrderBy(r => r.Name)
                .Select(r => new AppRoleViewContracts(r.Id, r.Name, r.Description, r.Requestable, r.MaxDurationDays, r.Privileged)).ToListAsync(ct);
    }
}
