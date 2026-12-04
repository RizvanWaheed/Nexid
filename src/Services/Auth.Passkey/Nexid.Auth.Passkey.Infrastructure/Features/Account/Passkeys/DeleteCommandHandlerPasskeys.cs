using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Passkey.Application.Abstractions;
using Nexid.Auth.Passkey.Application.Services;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;

namespace Nexid.Auth.Passkey.Infrastructure.Features.Account.Passkeys;

/// <summary>Handles <see cref="DeleteCommandPasskeys"/> (DELETE <c>/api/account/passkeys/{id:guid}</c>: Delete passkey).</summary>
public sealed class DeleteCommandHandlerPasskeys(ICurrentUserSecurity user, IPasskeyDbContextAbstractions db, IPasswordClientClientContracts passwords, PasskeyCredentialService credentials) : ICommandHandlerCqrs<DeleteCommandPasskeys, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteCommandPasskeys command, CancellationToken ct)
    {
        var id = command.Id;
        var remaining = await db.Credentials.CountAsync(c => c.UserId == user.UserId && c.Id != id, ct);
        if (remaining == 0 && !await passwords.HasPasswordAsync(user.UserId, ct))
            return OutcomeCqrs.Problem(409, "last_credential", "This is your only way to sign in. Set a password or add another passkey first.");
        await credentials.RemoveAsync(user.UserId, id, ct);
        return OutcomeCqrs.NoContent();
    }
}
