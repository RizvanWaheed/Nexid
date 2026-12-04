using Nexid.Auth.Password.Application.Services;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Password.Application.Features.Admin.UserPasswords;

/// <summary>Handles <see cref="UnlockCommandUserPasswords"/> (POST <c>/api/admin/users/{userId:guid}/password/unlock</c>: Unlock a locked-out account).</summary>
public sealed class UnlockCommandHandlerUserPasswords(IDirectoryClientClientContracts directory, PasswordService passwords, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<UnlockCommandUserPasswords, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UnlockCommandUserPasswords command, CancellationToken ct)
    {
        var userId = command.UserId;
        _ = await directory.GetUserAsync(userId, ct) ?? throw new NotFoundExceptionDomain("User");
        await passwords.UnlockAsync(userId, ct);
        await audit.RecordAsync(new AuditEntryAuditing("admin.user.unlocked") { TargetType = "user", TargetId = userId.ToString() }, ct);
        return OutcomeCqrs.NoContent();
    }
}
