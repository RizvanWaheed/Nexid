using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.OAuth.Application.Features.Admin.AppOAuth;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Admin.AppOAuth;

/// <summary>GET <c>/api/admin/apps/{appId:guid}/oauth</c>: Get OAuth/OIDC client settings.</summary>
public sealed class GetAppOAuth : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps/{appId:guid}/oauth");
        group.MapGet("/", (Guid appId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetQueryAppOAuth(appId), ct));
    }
}
