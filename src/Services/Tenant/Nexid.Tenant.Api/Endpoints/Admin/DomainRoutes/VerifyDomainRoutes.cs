using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Tenant.Application.Contracts;
using Nexid.Tenant.Application.Features.Admin.DomainRoutes;

namespace Nexid.Tenant.Api.Endpoints.Admin.DomainRoutes;

/// <summary>POST <c>/api/admin/tenant/domains/{id:guid}/verify</c>: Check the DNS TXT record that proves ownership of the domain.</summary>
public sealed class VerifyDomainRoutes : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/tenant/domains");
        group.MapPost("/{id:guid}/verify", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new VerifyCommandDomainRoutes(id), ct).ToHttpResultAsync());
    }
}
