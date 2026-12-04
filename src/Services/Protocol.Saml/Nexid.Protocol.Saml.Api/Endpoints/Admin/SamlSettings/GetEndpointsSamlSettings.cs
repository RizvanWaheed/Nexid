using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Saml.Application.Features.Admin.SamlSettings;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.Saml.Api.Endpoints.Admin.SamlSettings;

/// <summary>GET <c>/api/admin/saml/endpoints</c>: Get Nexid SAML endpoints and metadata URLs.</summary>
public sealed class GetEndpointsSamlSettings : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/saml");
        group.MapGet("/endpoints", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetEndpointsQuerySamlSettings(), ct));
    }
}
