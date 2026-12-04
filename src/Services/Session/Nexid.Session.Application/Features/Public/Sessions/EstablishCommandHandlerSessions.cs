using Nexid.Common.Cqrs;
using Nexid.Session.Application.Contracts;
using Nexid.Session.Application.Services;

namespace Nexid.Session.Application.Features.Public.Sessions;

/// <summary>Handles <see cref="EstablishCommandSessions"/> (POST <c>/api/session/establish</c>: Establish the session after authentication).</summary>
public sealed class EstablishCommandHandlerSessions(SignInOrchestratorServices flow) : ICommandHandlerCqrs<EstablishCommandSessions, EstablishSessionResponseContracts>
{
    public Task<EstablishSessionResponseContracts> HandleAsync(EstablishCommandSessions command, CancellationToken ct)
    {
        var req = command.Req;
        return flow.EstablishAsync(req.Assertion, req.RememberMe, ct);
    }
}
