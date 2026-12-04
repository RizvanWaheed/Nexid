using Nexid.Auth.Password.Application.Services;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Password.Application.Features.Admin.UserPasswords;

/// <summary>Handles <see cref="SendResetEmailCommandUserPasswords"/> (POST <c>/api/admin/users/{userId:guid}/password/reset-email</c>: Send a password reset e-mail).</summary>
public sealed class SendResetEmailCommandHandlerUserPasswords(ITenantContextTenancy tc, IDirectoryClientClientContracts directory, PasswordEmailService emails, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<SendResetEmailCommandUserPasswords, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(SendResetEmailCommandUserPasswords command, CancellationToken ct)
    {
        var userId = command.UserId;
        var user = await directory.GetUserAsync(userId, ct) ?? throw new NotFoundExceptionDomain("User");
        if (user.Source == IdentitySourceDomain.Ldap || user.Email is null) throw new ConflictExceptionDomain("This identity's password is not managed here.");
        await emails.SendResetAsync(user, tc.Require(), ct);
        await audit.RecordAsync(new AuditEntryAuditing("admin.user.password_reset_sent") { TargetType = "user", TargetId = userId.ToString() }, ct);
        return OutcomeCqrs.Accepted();
    }
}
