using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Tenant.Application.Contracts;
using Nexid.Tenant.Application.Features.Admin.DomainRoutes;

namespace Nexid.Tenant.Api.Endpoints.Admin.DomainRoutes;

/// <summary>PUT <c>/api/admin/tenant/domains/{id:guid}</c>: Change the identity provider or options of a domain route.</summary>
public sealed class UpdateDomainRoutes : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/tenant/domains");
        group.MapPut("/{id:guid}", (Guid id, DomainRouteInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateCommandDomainRoutes(id, input), ct).ToHttpResultAsync());
    }
}
