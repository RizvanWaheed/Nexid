using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Passkey.Application.Abstractions;
using Nexid.Auth.Passkey.Application.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;

namespace Nexid.Auth.Passkey.Application.Features.Account.Passkeys;

/// <summary>Handles <see cref="ListQueryPasskeys"/> (GET <c>/api/account/passkeys</c>: List my passkeys).</summary>
public sealed class ListQueryHandlerPasskeys(ICurrentUserSecurity user, [FromKeyedServices(DataSourcesCqrs.Read)] IPasskeyDbContextAbstractions db) : IQueryHandlerCqrs<ListQueryPasskeys, List<PasskeyViewContracts>>
{
    public async Task<List<PasskeyViewContracts>> HandleAsync(ListQueryPasskeys query, CancellationToken ct)
    {
        return await db.Credentials.AsNoTracking().Where(c => c.UserId == user.UserId).OrderBy(c => c.CreatedAt)
                .Select(c => new PasskeyViewContracts(c.Id, c.Nickname, c.CreatedAt, c.LastUsedAt, c.IsBackedUp, c.IsBackupEligible, c.Transports))
                .ToListAsync(ct);
    }
}
