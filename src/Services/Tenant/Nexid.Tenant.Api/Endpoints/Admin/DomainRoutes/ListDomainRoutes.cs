using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Tenant.Application.Contracts;
using Nexid.Tenant.Application.Features.Admin.DomainRoutes;

namespace Nexid.Tenant.Api.Endpoints.Admin.DomainRoutes;

/// <summary>GET <c>/api/admin/tenant/domains</c>: List e-mail domains routed to identity providers.</summary>
public sealed class ListDomainRoutes : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/tenant/domains");
        group.MapGet("/", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryDomainRoutes(), ct));
    }
}
