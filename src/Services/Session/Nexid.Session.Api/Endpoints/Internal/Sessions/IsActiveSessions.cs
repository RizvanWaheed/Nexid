using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Session.Application.Features.Internal.Sessions;
using Nexid.Common.Hosting;

namespace Nexid.Session.Api.Endpoints.Internal.Sessions;

/// <summary>GET <c>/internal/sessions/{id:guid}/active</c>: Is the session active.</summary>
public sealed class IsActiveSessions : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapGet("/sessions/{id:guid}/active", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new IsActiveQuerySessions(id), ct));
    }
}
