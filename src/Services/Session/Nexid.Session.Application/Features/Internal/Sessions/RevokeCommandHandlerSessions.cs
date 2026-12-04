using Nexid.Common.Cqrs;
using Nexid.Session.Application.Services;

namespace Nexid.Session.Application.Features.Internal.Sessions;

/// <summary>Handles <see cref="RevokeCommandSessions"/> (POST <c>/internal/sessions/{id:guid}/revoke</c>: Revoke a session).</summary>
public sealed class RevokeCommandHandlerSessions(SessionManagerServices sessions) : ICommandHandlerCqrs<RevokeCommandSessions, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RevokeCommandSessions command, CancellationToken ct)
    {
        var id = command.Id;
        var reason = command.Reason;
        await sessions.RevokeAsync([id], null, reason ?? "service_revoked", ct);
        return OutcomeCqrs.NoContent();
    }
}
