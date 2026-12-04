using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Contracts;
using Nexid.Directory.Application.Features.Admin.Groups;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Admin.Groups;

/// <summary>POST <c>/api/admin/groups/{id:guid}/roles</c>: Add role to group.</summary>
public sealed class AddRoleGroups : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/groups");
        group.MapPost("/{id:guid}/roles", (Guid id, GroupRoleInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new AddRoleCommandGroups(id, input), ct).ToHttpResultAsync());
    }
}
