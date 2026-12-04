using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Passkey.Application.Abstractions;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Passkey.Application.Features.Account.Passkeys;

/// <summary>Handles <see cref="RenameCommandPasskeys"/> (PATCH <c>/api/account/passkeys/{id:guid}</c>: Rename a passkey).</summary>
public sealed class RenameCommandHandlerPasskeys(ICurrentUserSecurity user, IPasskeyDbContextAbstractions db) : ICommandHandlerCqrs<RenameCommandPasskeys, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RenameCommandPasskeys command, CancellationToken ct)
    {
        var id = command.Id;
        var req = command.Req;
        var credential = await db.Credentials.FirstOrDefaultAsync(c => c.Id == id && c.UserId == user.UserId, ct) ?? throw new NotFoundExceptionDomain("Security key");
        var name = req.Nickname?.Trim();
        if (!string.IsNullOrEmpty(name)) credential.Nickname = name[..Math.Min(64, name.Length)];
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.NoContent();
    }
}
