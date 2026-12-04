using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Saml.Application.Features.Public.SamlIdp;
using Nexid.Common.Hosting;
using static Nexid.Protocol.Saml.Api.Endpoints.SamlIdentityProviderEndpointSupportPublic;

namespace Nexid.Protocol.Saml.Api.Endpoints.Public.SamlIdp;

/// <summary>GET <c>/saml/{tenant}/metadata</c>: IdP metadata.</summary>
public sealed class MetadataSamlIdp : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/saml/{tenant}");
        group.MapGet("/metadata", (string tenant, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new MetadataQuerySamlIdp(tenant), ct).ToHttpResultAsync());
    }
}
