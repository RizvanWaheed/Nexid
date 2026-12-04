using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Session.Application.Abstractions;
using Nexid.Session.Application.Services;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Session.Application.Features.Account.Sessions;

/// <summary>Handles <see cref="DeleteCommandSessions"/> (DELETE <c>/api/account/sessions/{id:guid}</c>: Sign out a session).</summary>
public sealed class DeleteCommandHandlerSessions(ICurrentUserSecurity user, ISessionDbContextAbstractions db, SessionManagerServices sessions, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<DeleteCommandSessions, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteCommandSessions command, CancellationToken ct)
    {
        var id = command.Id;
        if (!await db.Sessions.AnyAsync(s => s.Id == id && s.UserId == user.UserId, ct)) throw new NotFoundExceptionDomain("Session");
        await sessions.RevokeAsync([id], user.UserId, "user_revoked", ct);
        await audit.RecordAsync(new AuditEntryAuditing("user.session.revoked") { TargetType = "session", TargetId = id.ToString() }, ct);
        return OutcomeCqrs.NoContent();
    }
}
