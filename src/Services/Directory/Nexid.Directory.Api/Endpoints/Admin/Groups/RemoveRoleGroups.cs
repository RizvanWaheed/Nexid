using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Admin.Groups;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Admin.Groups;

/// <summary>DELETE <c>/api/admin/groups/{id:guid}/roles/{assignmentId:guid}</c>: Remove role from group.</summary>
public sealed class RemoveRoleGroups : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/groups");
        group.MapDelete("/{id:guid}/roles/{assignmentId:guid}", (Guid id, Guid assignmentId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RemoveRoleCommandGroups(id, assignmentId), ct).ToHttpResultAsync());
    }
}
