using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Admin.Groups;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Admin.Groups;

/// <summary>DELETE <c>/api/admin/groups/{id:guid}/members/{userId:guid}</c>: Remove member from group.</summary>
public sealed class RemoveMemberGroups : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/groups");
        group.MapDelete("/{id:guid}/members/{userId:guid}", (Guid id, Guid userId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RemoveMemberCommandGroups(id, userId), ct).ToHttpResultAsync());
    }
}
