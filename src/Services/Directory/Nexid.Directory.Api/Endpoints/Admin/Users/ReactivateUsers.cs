using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Admin.Users;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Admin.Users;

/// <summary>POST <c>/api/admin/users/{id:guid}/reactivate</c>: Reactivate user.</summary>
public sealed class ReactivateUsers : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/users");
        group.MapPost("/{id:guid}/reactivate", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new ReactivateCommandUsers(id), ct).ToHttpResultAsync());
    }
}
