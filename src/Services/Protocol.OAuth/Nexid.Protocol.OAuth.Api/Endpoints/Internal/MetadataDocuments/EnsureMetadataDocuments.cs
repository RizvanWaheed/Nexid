using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Features.Internal.MetadataDocuments;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Internal.MetadataDocuments;

/// <summary>POST <c>/internal/oauth/client-metadata-documents</c>: Register or refresh a client from its metadata document.</summary>
public sealed class EnsureMetadataDocuments : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/oauth");
        group.MapPost("/client-metadata-documents", (MetadataDocumentClientContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new EnsureCommandMetadataDocuments(request), ct));
    }
}
