using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Abstractions;

namespace Nexid.Tenant.Application.Features.Internal.Tenants;

/// <summary>Handles <see cref="GetChildrenQueryTenants"/> (GET <c>/internal/tenants/{id:guid}/children</c>: List child tenants).</summary>
public sealed class GetChildrenQueryHandlerTenants([FromKeyedServices(DataSourcesCqrs.Read)] ITenantDbContextAbstractions db) : IQueryHandlerCqrs<GetChildrenQueryTenants, List<TenantChildDtoContracts>>
{
    public async Task<List<TenantChildDtoContracts>> HandleAsync(GetChildrenQueryTenants query, CancellationToken ct)
    {
        var id = query.Id;
        return await db.Tenants.AsNoTracking().Where(t => t.ParentTenantId == id).OrderBy(t => t.Name)
                .Select(t => new TenantChildDtoContracts(t.Id, t.Slug, t.Name)).ToListAsync(ct);
    }
}
