using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Tenant.Application.Features.Internal.Tenants;
using Nexid.Common.Hosting;

namespace Nexid.Tenant.Api.Endpoints.Internal.Tenants;

/// <summary>GET <c>/internal/tenants/{id:guid}</c>: Get tenant.</summary>
public sealed class GetByIdTenants : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/tenants");
        group.MapGet("/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetByIdQueryTenants(id), ct).ToHttpResultAsync());
    }
}
