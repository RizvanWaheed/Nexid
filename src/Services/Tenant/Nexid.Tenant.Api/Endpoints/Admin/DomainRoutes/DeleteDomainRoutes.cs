using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Tenant.Application.Contracts;
using Nexid.Tenant.Application.Features.Admin.DomainRoutes;

namespace Nexid.Tenant.Api.Endpoints.Admin.DomainRoutes;

/// <summary>DELETE <c>/api/admin/tenant/domains/{id:guid}</c>: Stop routing a domain.</summary>
public sealed class DeleteDomainRoutes : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/tenant/domains");
        group.MapDelete("/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DeleteCommandDomainRoutes(id), ct).ToHttpResultAsync());
    }
}
