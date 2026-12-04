using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Services;

namespace Nexid.Tenant.Application.Features.Internal.Tenants;

/// <summary>Handles <see cref="GetByIdQueryTenants"/> (GET <c>/internal/tenants/{id:guid}</c>: Get tenant).</summary>
public sealed class GetByIdQueryHandlerTenants(LocalTenantDirectoryServices tenants) : IQueryHandlerCqrs<GetByIdQueryTenants, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(GetByIdQueryTenants query, CancellationToken ct)
    {
        var id = query.Id;
        return await tenants.GetByIdAsync(id, ct) is { } t ? OutcomeCqrs.Ok(t) : OutcomeCqrs.NotFound();
    }
}
