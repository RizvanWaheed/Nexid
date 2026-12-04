using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Session.Application.Features.Internal.Sessions;
using Nexid.Common.Hosting;

namespace Nexid.Session.Api.Endpoints.Internal.Sessions;

/// <summary>POST <c>/internal/sessions/{id:guid}/revoke</c>: Revoke a session.</summary>
public sealed class RevokeSessions : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapPost("/sessions/{id:guid}/revoke", (Guid id, string? reason, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RevokeCommandSessions(id, reason), ct).ToHttpResultAsync());
    }
}
