using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Admin.Groups;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Admin.Groups;

/// <summary>DELETE <c>/api/admin/groups/{id:guid}</c>: Delete group.</summary>
public sealed class DeleteGroups : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/groups");
        group.MapDelete("/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DeleteCommandGroups(id), ct).ToHttpResultAsync());
    }
}
