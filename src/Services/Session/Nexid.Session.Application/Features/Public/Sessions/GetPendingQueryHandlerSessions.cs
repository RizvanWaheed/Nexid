using Nexid.Common.Cqrs;
using Nexid.Session.Application.Contracts;
using Nexid.Session.Application.Services;

namespace Nexid.Session.Application.Features.Public.Sessions;

/// <summary>Handles <see cref="GetPendingQuerySessions"/> (POST <c>/api/session/pending</c>: Get the pending sign-in state).</summary>
public sealed class GetPendingQueryHandlerSessions(SignInOrchestratorServices flow) : IQueryHandlerCqrs<GetPendingQuerySessions, PendingStatusResponseContracts>
{
    public Task<PendingStatusResponseContracts> HandleAsync(GetPendingQuerySessions query, CancellationToken ct)
    {
        var req = query.Req;
        return flow.GetPendingAsync(req.PendingToken, ct);
    }
}
