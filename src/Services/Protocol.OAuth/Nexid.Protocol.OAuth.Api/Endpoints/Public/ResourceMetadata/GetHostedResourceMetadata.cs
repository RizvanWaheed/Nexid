using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Protocol.OAuth.Api.Endpoints;
using Nexid.Protocol.OAuth.Application.Features.Public.ResourceMetadata;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Public.ResourceMetadata;

/// <summary>GET <c>/api/oauth/protected-resources/{organisation}?resource=…</c>: hosted RFC 9728 metadata of an organisation's API resource.</summary>
public sealed class GetHostedResourceMetadata : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/oauth/protected-resources");
        group.MapGet("/{organisation}", async (string organisation, string? resource, HttpContext http, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            ResourceMetadataSupportPublic.Respond(http, await dispatcher.QueryAsync(new GetHostedQueryResourceMetadata(organisation, resource), ct)));
    }
}
