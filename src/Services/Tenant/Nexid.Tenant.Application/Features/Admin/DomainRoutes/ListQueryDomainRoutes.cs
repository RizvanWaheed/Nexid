using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Contracts;

namespace Nexid.Tenant.Application.Features.Admin.DomainRoutes;

/// <summary>GET <c>/api/admin/tenant/domains</c>: List e-mail domains routed to identity providers.</summary>
public sealed record ListQueryDomainRoutes : IQueryCqrs<IReadOnlyList<DomainRouteViewContracts>>;
