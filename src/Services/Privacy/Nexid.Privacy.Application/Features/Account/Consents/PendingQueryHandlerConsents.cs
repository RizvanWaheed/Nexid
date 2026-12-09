using Nexid.Auth.Security;
using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Services;

namespace Nexid.Privacy.Application.Features.Account.Consents;

/// <summary>Handles <see cref="PendingQueryConsents"/> (GET <c>/api/account/privacy/consents/pending</c>: Purposes to ask about after sign-in.)</summary>
public sealed class PendingQueryHandlerConsents(ICurrentUserSecurity me, ConsentService consents) : IQueryHandlerCqrs<PendingQueryConsents, IReadOnlyList<ConsentPurposeViewContracts>>
{
    public async Task<IReadOnlyList<ConsentPurposeViewContracts>> HandleAsync(PendingQueryConsents query, CancellationToken ct)
    {
        return await consents.PendingAsync(me.UserId, ct);
    }
}
