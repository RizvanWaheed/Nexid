using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Admin.Users;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Admin.Users;

/// <summary>DELETE <c>/api/admin/users/{id:guid}/roles/{assignmentId:guid}</c>: Remove a role from user.</summary>
public sealed class RemoveRoleUsers : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/users");
        group.MapDelete("/{id:guid}/roles/{assignmentId:guid}", (Guid id, Guid assignmentId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RemoveRoleCommandUsers(id, assignmentId), ct).ToHttpResultAsync());
    }
}
