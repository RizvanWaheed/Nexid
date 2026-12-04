using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Saml.Application.Features.Admin.AppSaml;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.Saml.Api.Endpoints.Admin.AppSaml;

/// <summary>GET <c>/api/admin/apps/{appId:guid}/saml</c>: Get SAML service provider settings.</summary>
public sealed class GetAppSaml : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps/{appId:guid}/saml");
        group.MapGet("/", (Guid appId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetQueryAppSaml(appId), ct).ToHttpResultAsync());
    }
}
