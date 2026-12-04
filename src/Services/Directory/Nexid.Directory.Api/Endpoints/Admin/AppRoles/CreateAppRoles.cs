using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Contracts;
using Nexid.Directory.Application.Features.Admin.AppRoles;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Admin.AppRoles;

/// <summary>POST <c>/api/admin/apps/{appId:guid}/roles</c>: Add role to app.</summary>
public sealed class CreateAppRoles : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps/{appId:guid}");
        group.MapPost("/roles", (Guid appId, AppRoleInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CreateCommandAppRoles(appId, input), ct).ToHttpResultAsync());
    }
}
