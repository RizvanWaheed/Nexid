using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Tenant.Application.Contracts;
using Nexid.Tenant.Application.Features.Admin.DomainRoutes;

namespace Nexid.Tenant.Api.Endpoints.Admin.DomainRoutes;

/// <summary>POST <c>/api/admin/tenant/domains</c>: Route an e-mail domain to an identity provider.</summary>
public sealed class CreateDomainRoutes : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/tenant/domains");
        group.MapPost("/", (DomainRouteInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CreateCommandDomainRoutes(input), ct).ToHttpResultAsync());
    }
}
