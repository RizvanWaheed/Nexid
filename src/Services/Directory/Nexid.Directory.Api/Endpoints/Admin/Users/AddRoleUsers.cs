using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Contracts;
using Nexid.Directory.Application.Features.Admin.Users;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Admin.Users;

/// <summary>POST <c>/api/admin/users/{id:guid}/roles</c>: Assign a role to user.</summary>
public sealed class AddRoleUsers : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/users");
        group.MapPost("/{id:guid}/roles", (Guid id, AssignRoleRequestContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new AddRoleCommandUsers(id, input), ct).ToHttpResultAsync());
    }
}
