using Nexid.Auth.Security;
using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Services;

namespace Nexid.Privacy.Application.Features.Account.Consents;

/// <summary>Handles <see cref="ListQueryConsents"/> (GET <c>/api/account/privacy/consents</c>: The user's choices for each purpose.)</summary>
public sealed class ListQueryHandlerConsents(ICurrentUserSecurity me, ConsentService consents) : IQueryHandlerCqrs<ListQueryConsents, IReadOnlyList<MyConsentViewContracts>>
{
    public async Task<IReadOnlyList<MyConsentViewContracts>> HandleAsync(ListQueryConsents query, CancellationToken ct)
    {
        return await consents.MineAsync(me.UserId, ct);
    }
}
