using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Application.Features.Admin.Users;

/// <summary>Handles <see cref="RevokeSessionsCommandUsers"/> (POST <c>/api/admin/users/{id:guid}/revoke-sessions</c>: Revoke sessions).</summary>
public sealed class RevokeSessionsCommandHandlerUsers(IDirectoryDbContextAbstractions db, IEventPublisherMessaging events, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<RevokeSessionsCommandUsers, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RevokeSessionsCommandUsers command, CancellationToken ct)
    {
        var id = command.Id;
        if (!await db.Users.AnyAsync(u => u.Id == id, ct)) throw new NotFoundExceptionDomain("User");
        events.Enqueue(new SessionsRevocationRequestedEvents(id, "admin_revoked"));
        await audit.RecordAsync(new AuditEntryAuditing("admin.session.revoked_bulk") { TargetType = "user", TargetId = id.ToString() }, ct);
        return OutcomeCqrs.Accepted();
    }
}
