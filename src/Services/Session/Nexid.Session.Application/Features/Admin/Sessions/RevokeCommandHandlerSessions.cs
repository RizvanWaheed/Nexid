using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Session.Application.Services;

namespace Nexid.Session.Application.Features.Admin.Sessions;

/// <summary>Handles <see cref="RevokeCommandSessions"/> (DELETE <c>/api/admin/sessions/{id:guid}</c>: Revoke a session).</summary>
public sealed class RevokeCommandHandlerSessions(ICurrentUserSecurity user, SessionManagerServices sessions, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<RevokeCommandSessions, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RevokeCommandSessions command, CancellationToken ct)
    {
        var id = command.Id;
        if (await sessions.RevokeAsync([id], user.UserId, "admin_revoked", ct) == 0)
            return OutcomeCqrs.Problem(404, "not_found", "Active session not found.");
        await audit.RecordAsync(new AuditEntryAuditing("admin.session.revoked") { TargetType = "session", TargetId = id.ToString() }, ct);
        return OutcomeCqrs.NoContent();
    }
}
