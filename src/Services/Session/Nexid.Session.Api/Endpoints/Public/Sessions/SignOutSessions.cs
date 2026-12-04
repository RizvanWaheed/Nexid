using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Session.Application.Features.Public.Sessions;
using Nexid.Common.Hosting;

namespace Nexid.Session.Api.Endpoints.Public.Sessions;

/// <summary>POST <c>/api/session/logout</c>: Sign out.</summary>
public sealed class SignOutSessions : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/session");
        group.MapPost("/logout", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new SignOutCommandSessions(), ct).ToHttpResultAsync());
    }
}
