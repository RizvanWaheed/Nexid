using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Saml.Application.Features.Public.SamlSp;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.Saml.Api.Endpoints.Public.SamlSp;

/// <summary>GET <c>/saml/{tenant}/sp/metadata</c>: SP metadata (Nexid as service provider).</summary>
public sealed class MetadataSamlSp : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/saml/{tenant}/sp");
        group.MapGet("/metadata", (string tenant, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new MetadataQuerySamlSp(tenant), ct).ToHttpResultAsync());
    }
}
