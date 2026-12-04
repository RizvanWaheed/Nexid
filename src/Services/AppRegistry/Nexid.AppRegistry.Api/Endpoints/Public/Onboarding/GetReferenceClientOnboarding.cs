using Microsoft.Extensions.Options;
using Nexid.AppRegistry.Application.Features.Public.Onboarding;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.AppRegistry.Api.Endpoints.Public.Onboarding;

/// <summary>GET <c>/api/onboarding/reference-client</c>: Get reference client.</summary>
/// <remarks>Public configuration of the bundled sample SPA (/reference) for the tenant resolved by the gateway.</remarks>
public sealed class GetReferenceClientOnboarding : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/onboarding");
        group.MapGet("/reference-client", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetReferenceClientQueryOnboarding(), ct));
    }
}
