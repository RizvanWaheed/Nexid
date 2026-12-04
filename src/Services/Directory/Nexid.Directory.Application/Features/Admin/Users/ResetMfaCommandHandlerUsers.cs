using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Security;
using Nexid.Directory.Application.Abstractions;
using static Nexid.Directory.Application.Features.Admin.AdminUserSupportAdmin;

namespace Nexid.Directory.Application.Features.Admin.Users;

/// <summary>Handles <see cref="ResetMfaCommandUsers"/> (POST <c>/api/admin/users/{id:guid}/reset-mfa</c>: Reset MFA).</summary>
public sealed class ResetMfaCommandHandlerUsers(ICurrentUserSecurity me, IDirectoryDbContextAbstractions db, IEventPublisherMessaging events, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<ResetMfaCommandUsers, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(ResetMfaCommandUsers command, CancellationToken ct)
    {
        var id = command.Id;
        var user = await LoadOther(db, id, me, ct);
        events.Enqueue(new MfaResetRequestedEvents(user.Id));
        await audit.RecordAsync(new AuditEntryAuditing("admin.user.mfa_reset") { TargetType = "user", TargetId = id.ToString() }, ct);
        return OutcomeCqrs.Accepted();
    }
}
