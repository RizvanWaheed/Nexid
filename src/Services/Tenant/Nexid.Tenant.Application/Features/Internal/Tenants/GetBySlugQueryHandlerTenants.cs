using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Services;

namespace Nexid.Tenant.Application.Features.Internal.Tenants;

/// <summary>Handles <see cref="GetBySlugQueryTenants"/> (GET <c>/internal/tenants/by-slug/{slug}</c>: Get by slug).</summary>
public sealed class GetBySlugQueryHandlerTenants(LocalTenantDirectoryServices tenants) : IQueryHandlerCqrs<GetBySlugQueryTenants, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(GetBySlugQueryTenants query, CancellationToken ct)
    {
        var slug = query.Slug;
        return await tenants.GetBySlugAsync(slug, ct) is { } t ? OutcomeCqrs.Ok(t) : OutcomeCqrs.NotFound();
    }
}
