using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Tenant.Application.Features.Internal.Tenants;
using Nexid.Common.Hosting;

namespace Nexid.Tenant.Api.Endpoints.Internal.Tenants;

/// <summary>GET <c>/internal/tenants/by-slug/{slug}</c>: Get by slug.</summary>
public sealed class GetBySlugTenants : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/tenants");
        group.MapGet("/by-slug/{slug}", (string slug, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetBySlugQueryTenants(slug), ct).ToHttpResultAsync());
    }
}
