using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Tenant.Application.Features.Internal.Tenants;
using Nexid.Common.Hosting;

namespace Nexid.Tenant.Api.Endpoints.Internal.Tenants;

/// <summary>GET <c>/internal/tenants/{id:guid}/children</c>: List child tenants.</summary>
public sealed class GetChildrenTenants : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/tenants");
        group.MapGet("/{id:guid}/children", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetChildrenQueryTenants(id), ct));
    }
}
