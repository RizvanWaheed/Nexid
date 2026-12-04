using System.Text;
using System.Text.Encodings.Web;
using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.WsFederation.Application.Features.Public.WsFederationProtocol;
using Nexid.Common.Hosting;
using static Nexid.Protocol.WsFederation.Api.Endpoints.WsFederationEndpointSupportPublic;

namespace Nexid.Protocol.WsFederation.Api.Endpoints.Public.WsFederationProtocol;

/// <summary>GET <c>/wsfed/{tenant}/FederationMetadata/2007-06/FederationMetadata.xml</c>: Federation metadata.</summary>
public sealed class MetadataWsFederationProtocol : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/wsfed/{tenant}");
        group.MapGet("/FederationMetadata/2007-06/FederationMetadata.xml", (string tenant, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new MetadataQueryWsFederationProtocol(tenant), ct).ToHttpResultAsync());
    }
}
