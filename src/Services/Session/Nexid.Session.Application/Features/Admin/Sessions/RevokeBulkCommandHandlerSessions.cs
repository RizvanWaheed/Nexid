using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Session.Application.Contracts;
using Nexid.Session.Application.Services;

namespace Nexid.Session.Application.Features.Admin.Sessions;

/// <summary>Handles <see cref="RevokeBulkCommandSessions"/> (POST <c>/api/admin/sessions/revoke</c>: Revoke sessions in bulk).</summary>
public sealed class RevokeBulkCommandHandlerSessions(ICurrentUserSecurity user, SessionManagerServices sessions, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<RevokeBulkCommandSessions, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RevokeBulkCommandSessions command, CancellationToken ct)
    {
        var input = command.Input;
        var reason = string.IsNullOrWhiteSpace(input.Reason) ? "admin_bulk_revoked" : input.Reason.Trim();
        var own = user.SessionId;
        int count;
        if (input.SessionIds is { Count: > 0 })
            count = await sessions.RevokeAsync(input.SessionIds.Where(id => id != own), user.UserId, reason, ct);
        else if (input.UserId is Guid target)
            count = await sessions.RevokeAllForUserAsync(target, own, user.UserId, reason, ct);
        else if (input.AllUsers)
            count = await sessions.RevokeAsync((await sessions.ListActiveAsync(null, ct)).Select(s => s.Id).Where(id => id != own), user.UserId, reason, ct);
        else
            return OutcomeCqrs.Problem(400, "nothing_selected", "Select sessions, a user, or all users.");

        await audit.RecordAsync(new AuditEntryAuditing("admin.session.revoked_bulk")
        {
            Data = new { count, input.UserId, allUsers = input.AllUsers, sessions = input.SessionIds?.Count, reason },
        }, ct);
        return OutcomeCqrs.Ok(new RevokeCountResponseContracts(count));
    }
}
