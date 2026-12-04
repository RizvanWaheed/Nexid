using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Admin.AppRoles;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Admin.AppRoles;

/// <summary>GET <c>/api/admin/apps/{appId:guid}/roles</c>: List roles of application.</summary>
public sealed class QueryAppRoles : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps/{appId:guid}");
        group.MapGet("/roles", (Guid appId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryAppRoles(appId), ct));
    }
}
