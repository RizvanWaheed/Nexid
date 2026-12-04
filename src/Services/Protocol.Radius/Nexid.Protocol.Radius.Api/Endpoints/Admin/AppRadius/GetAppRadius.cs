using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Radius.Application.Features.Admin.AppRadius;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.Radius.Api.Endpoints.Admin.AppRadius;

/// <summary>GET <c>/api/admin/apps/{appId:guid}/radius</c>: Get RADIUS settings.</summary>
public sealed class GetAppRadius : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps/{appId:guid}/radius");
        group.MapGet("/", (Guid appId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetQueryAppRadius(appId), ct));
    }
}
