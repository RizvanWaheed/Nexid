using Nexid.Common.Cqrs;
using Nexid.Session.Application.Services;

namespace Nexid.Session.Application.Features.Internal.Sessions;

/// <summary>Handles <see cref="IntrospectCommandSessions"/> (POST <c>/internal/sessions/introspect</c>: Introspect a session cookie).</summary>
public sealed class IntrospectCommandHandlerSessions(SessionManagerServices sessions) : ICommandHandlerCqrs<IntrospectCommandSessions, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(IntrospectCommandSessions command, CancellationToken ct)
    {
        var req = command.Req;
        return await sessions.IntrospectAsync(req.Token, ct) is { } info ? OutcomeCqrs.Ok(info) : OutcomeCqrs.Ok(new { active = false });
    }
}
