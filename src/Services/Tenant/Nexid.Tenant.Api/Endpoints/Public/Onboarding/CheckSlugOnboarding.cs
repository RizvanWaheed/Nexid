using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Tenant.Application.Features.Public.Onboarding;
using Nexid.Common.Hosting;

namespace Nexid.Tenant.Api.Endpoints.Public.Onboarding;

/// <summary>GET <c>/api/onboarding/slug-available</c>: Get slug available.</summary>
public sealed class CheckSlugOnboarding : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/onboarding");
        group.MapGet("/slug-available", (string? slug, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new CheckSlugQueryOnboarding(slug), ct));
    }
}
