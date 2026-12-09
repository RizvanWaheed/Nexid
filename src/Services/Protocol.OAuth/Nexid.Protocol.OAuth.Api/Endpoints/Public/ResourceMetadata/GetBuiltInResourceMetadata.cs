using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Protocol.OAuth.Api.Endpoints;
using Nexid.Protocol.OAuth.Application.Features.Public.ResourceMetadata;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Public.ResourceMetadata;

/// <summary>GET <c>/.well-known/oauth-protected-resource/{**path}</c>: RFC 9728 metadata of one of Nexid's own APIs.</summary>
public sealed class GetBuiltInResourceMetadata : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/.well-known/oauth-protected-resource");
        group.MapGet("/{**path}", async (string? path, HttpContext http, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            ResourceMetadataSupportPublic.Respond(http, await dispatcher.QueryAsync(new GetBuiltInQueryResourceMetadata(path), ct)));
    }
}
