using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Session.Application.Features.Admin.Sessions;
using Nexid.Common.Hosting;

namespace Nexid.Session.Api.Endpoints.Admin.Sessions;

/// <summary>DELETE <c>/api/admin/sessions/{id:guid}</c>: Revoke a session.</summary>
public sealed class RevokeSessions : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/sessions");
        group.MapDelete("/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RevokeCommandSessions(id), ct).ToHttpResultAsync());
    }
}
