using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Session.Application.Contracts;
using Nexid.Session.Application.Features.Public.Sessions;
using Nexid.Common.Hosting;

namespace Nexid.Session.Api.Endpoints.Public.Sessions;

/// <summary>POST <c>/api/session/establish</c>: Establish the session after authentication.</summary>
public sealed class EstablishSessions : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/session");
        group.MapPost("/establish", (EstablishSessionRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new EstablishCommandSessions(req), ct));
    }
}
