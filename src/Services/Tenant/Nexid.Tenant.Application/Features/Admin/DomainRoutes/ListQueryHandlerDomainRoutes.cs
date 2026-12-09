using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;
using Nexid.Common.Cqrs;
using Nexid.Common.SharedKernel;
using Nexid.Tenant.Application.Contracts;
using Nexid.Tenant.Application.Features.Common;
using Nexid.Tenant.Application.Services;

namespace Nexid.Tenant.Application.Features.Admin.DomainRoutes;

/// <summary>Handles <see cref="ListQueryDomainRoutes"/> (GET <c>/api/admin/tenant/domains</c>: List e-mail domains routed to identity providers.)</summary>
public sealed class ListQueryHandlerDomainRoutes(DomainRouteService routes) : IQueryHandlerCqrs<ListQueryDomainRoutes, IReadOnlyList<DomainRouteViewContracts>>
{
    public async Task<IReadOnlyList<DomainRouteViewContracts>> HandleAsync(ListQueryDomainRoutes query, CancellationToken ct)
    {
        return await routes.ListAsync(ct);
    }
}
