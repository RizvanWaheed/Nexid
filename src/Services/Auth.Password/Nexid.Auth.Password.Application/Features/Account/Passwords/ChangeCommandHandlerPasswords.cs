using Nexid.Auth.Password.Application.Services;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Password.Application.Features.Account.Passwords;

/// <summary>Handles <see cref="ChangeCommandPasswords"/> (POST <c>/api/account/password</c>: Change my password).</summary>
public sealed class ChangeCommandHandlerPasswords(ICurrentUserSecurity user, ITenantContextTenancy tc, IDirectoryClientClientContracts directory, PasswordService passwords, IEventPublisherMessaging events, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<ChangeCommandPasswords, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(ChangeCommandPasswords command, CancellationToken ct)
    {
        var req = command.Req;
        var tenant = tc.Require();
        var profile = await directory.GetUserAsync(user.UserId, ct) ?? throw new NotFoundExceptionDomain("User");
        if (await passwords.ExistsAsync(user.UserId, ct))
        {
            var check = await passwords.VerifyAsync(user.UserId, req.CurrentPassword ?? string.Empty, tenant.PasswordPolicy, ct);
            if (check != PasswordCheckServices.Valid)
                return OutcomeCqrs.Problem(400, "invalid_current_password", "The current password is incorrect.");
        }
        await passwords.SetAsync(profile, req.NewPassword, tenant, ct);
        events.Enqueue(new PasswordChangedEvents(user.UserId, user.SessionId));
        await audit.RecordAsync(new AuditEntryAuditing("user.password.changed") { TargetType = "user", TargetId = user.UserId.ToString() }, ct);
        return OutcomeCqrs.NoContent();
    }
}
