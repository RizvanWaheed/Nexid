using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Session.Application.Contracts;
using Nexid.Session.Application.Features.Public.Sessions;
using Nexid.Common.Hosting;

namespace Nexid.Session.Api.Endpoints.Public.Sessions;

/// <summary>POST <c>/api/session/pending</c>: Get the pending sign-in state.</summary>
public sealed class GetPendingSessions : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/session");
        group.MapPost("/pending", (PendingStatusRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetPendingQuerySessions(req), ct));
    }
}
