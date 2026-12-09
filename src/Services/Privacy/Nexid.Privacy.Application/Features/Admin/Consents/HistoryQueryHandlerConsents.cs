using Nexid.Auth.Security;
using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Services;

namespace Nexid.Privacy.Application.Features.Admin.Consents;

/// <summary>Handles <see cref="HistoryQueryConsents"/> (GET <c>/api/admin/privacy/consents</c>: A user's consent history.)</summary>
public sealed class HistoryQueryHandlerConsents(ConsentService consents) : IQueryHandlerCqrs<HistoryQueryConsents, IReadOnlyList<ConsentRecordViewContracts>>
{
    public async Task<IReadOnlyList<ConsentRecordViewContracts>> HandleAsync(HistoryQueryConsents query, CancellationToken ct)
    {
        return await consents.HistoryAsync(query.UserId, ct);
    }
}
