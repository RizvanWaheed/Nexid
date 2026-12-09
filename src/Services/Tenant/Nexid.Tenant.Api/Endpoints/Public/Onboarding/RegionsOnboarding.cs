using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Tenant.Application.Contracts;
using Nexid.Tenant.Application.Features.Public.Onboarding;

namespace Nexid.Tenant.Api.Endpoints.Public.Onboarding;

/// <summary>GET <c>/api/onboarding/regions</c>: Regions a new organisation can be created in (data residency).</summary>
public sealed class RegionsOnboarding : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/onboarding");
        group.MapGet("/regions", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new RegionsQueryOnboarding(), ct));
    }
}
