using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Federation.Application.Abstractions;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Federation.Application.Features.Account.ExternalLogins;

/// <summary>Handles <see cref="DeleteCommandExternalLogins"/> (DELETE <c>/api/account/external-logins/{id:guid}</c>: Delete external login).</summary>
public sealed class DeleteCommandHandlerExternalLogins(ICurrentUserSecurity user, IFederationDbContextAbstractions db, IPasswordClientClientContracts passwords, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<DeleteCommandExternalLogins, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteCommandExternalLogins command, CancellationToken ct)
    {
        var id = command.Id;
        var link = await db.Logins.FirstOrDefaultAsync(l => l.Id == id && l.UserId == user.UserId, ct) ?? throw new NotFoundExceptionDomain("Linked login");
        var others = await db.Logins.CountAsync(l => l.UserId == user.UserId && l.Id != id, ct);
        if (others == 0 && !await passwords.HasPasswordAsync(user.UserId, ct))
            return OutcomeCqrs.Problem(409, "last_credential", "Set a password before unlinking your only sign-in method.");
        db.Logins.Remove(link);
        audit.Enqueue(new AuditEntryAuditing("user.external_login.unlinked") { TargetType = "user", TargetId = user.UserId.ToString(), Data = new { link.ProviderId } });
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.NoContent();
    }
}
