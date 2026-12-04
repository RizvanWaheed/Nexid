using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Admin.AppRoles;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Admin.AppRoles;

/// <summary>DELETE <c>/api/admin/apps/{appId:guid}/roles/{roleId:guid}</c>: Remove role from app.</summary>
public sealed class DeleteAppRoles : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps/{appId:guid}");
        group.MapDelete("/roles/{roleId:guid}", (Guid appId, Guid roleId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DeleteCommandAppRoles(appId, roleId), ct).ToHttpResultAsync());
    }
}
