using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Session.Application.Contracts;
using Nexid.Session.Application.Services;

namespace Nexid.Session.Application.Features.Account.Sessions;

/// <summary>Handles <see cref="RevokeOthersCommandSessions"/> (POST <c>/api/account/sessions/revoke-others</c>: Sign out all other sessions).</summary>
public sealed class RevokeOthersCommandHandlerSessions(ICurrentUserSecurity user, SessionManagerServices sessions, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<RevokeOthersCommandSessions, RevokeCountResponseContracts>
{
    public async Task<RevokeCountResponseContracts> HandleAsync(RevokeOthersCommandSessions command, CancellationToken ct)
    {
        var count = await sessions.RevokeAllForUserAsync(user.UserId, user.SessionId, user.UserId, "user_revoked_others", ct);
        await audit.RecordAsync(new AuditEntryAuditing("user.session.revoked_bulk") { TargetType = "user", TargetId = user.UserId.ToString(), Data = new { count } }, ct);
        return new RevokeCountResponseContracts(count);
    }
}
