using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.WsFederation.Application.Features.Admin.AppWsFederation;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.WsFederation.Api.Endpoints.Admin.AppWsFederation;

/// <summary>GET <c>/api/admin/apps/{appId:guid}/wsfed</c>: Get WS-Federation settings.</summary>
public sealed class GetAppWsFederation : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps/{appId:guid}/wsfed");
        group.MapGet("/", (Guid appId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetQueryAppWsFederation(appId), ct).ToHttpResultAsync());
    }
}
