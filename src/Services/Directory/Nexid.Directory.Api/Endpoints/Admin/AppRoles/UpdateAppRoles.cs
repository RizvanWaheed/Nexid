using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Contracts;
using Nexid.Directory.Application.Features.Admin.AppRoles;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Admin.AppRoles;

/// <summary>PUT <c>/api/admin/apps/{appId:guid}/roles/{roleId:guid}</c>: Update role.</summary>
public sealed class UpdateAppRoles : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps/{appId:guid}");
        group.MapPut("/roles/{roleId:guid}", (Guid appId, Guid roleId, AppRoleInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateCommandAppRoles(appId, roleId, input), ct).ToHttpResultAsync());
    }
}
