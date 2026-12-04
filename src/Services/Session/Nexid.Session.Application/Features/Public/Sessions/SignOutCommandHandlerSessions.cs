using Nexid.Common.Cqrs;
using Nexid.Session.Application.Services;

namespace Nexid.Session.Application.Features.Public.Sessions;

/// <summary>Handles <see cref="SignOutCommandSessions"/> (POST <c>/api/session/logout</c>: Sign out).</summary>
public sealed class SignOutCommandHandlerSessions(SignInOrchestratorServices flow) : ICommandHandlerCqrs<SignOutCommandSessions, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(SignOutCommandSessions command, CancellationToken ct)
    {
        await flow.SignOutAsync(ct);
        return OutcomeCqrs.Ok(new { status = "ok" });
    }
}
