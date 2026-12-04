using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Tenant.Application.Abstractions;
using Nexid.Tenant.Application.Contracts;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>Handles <see cref="QueryChildrenQueryTenantSettings"/> (GET <c>/api/admin/tenant/children</c>: List child tenants).</summary>
public sealed class QueryChildrenQueryHandlerTenantSettings(ITenantContextTenancy tc, [FromKeyedServices(DataSourcesCqrs.Read)] ITenantDbContextAbstractions db, IDirectoryClientClientContracts directory) : IQueryHandlerCqrs<QueryChildrenQueryTenantSettings, List<ChildTenantViewContracts>>
{
    public async Task<List<ChildTenantViewContracts>> HandleAsync(QueryChildrenQueryTenantSettings query, CancellationToken ct)
    {
        var id = tc.Require().Id;
        var children = await db.Tenants.AsNoTracking().Where(t => t.ParentTenantId == id).OrderBy(t => t.Name)
            .Select(t => new { t.Id, t.Slug, t.Name, t.Status, t.CreatedAt, Grandchildren = db.Tenants.Count(c => c.ParentTenantId == t.Id) })
            .ToListAsync(ct);
        var result = new List<ChildTenantViewContracts>(children.Count);
        foreach (var c in children)
            result.Add(new ChildTenantViewContracts(c.Id, c.Slug, c.Name, c.Status, c.CreatedAt, await directory.CountActiveAsync(c.Id, ct), c.Grandchildren));
        return result;
    }
}
