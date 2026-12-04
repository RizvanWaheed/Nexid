using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Admin.Users;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Admin.Users;

/// <summary>POST <c>/api/admin/users/{id:guid}/revoke-sessions</c>: Revoke sessions.</summary>
public sealed class RevokeSessionsUsers : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/users");
        group.MapPost("/{id:guid}/revoke-sessions", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RevokeSessionsCommandUsers(id), ct).ToHttpResultAsync());
    }
}
