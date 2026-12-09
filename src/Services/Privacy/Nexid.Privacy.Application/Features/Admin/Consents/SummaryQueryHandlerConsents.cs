using Nexid.Auth.Security;
using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Services;

namespace Nexid.Privacy.Application.Features.Admin.Consents;

/// <summary>Handles <see cref="SummaryQueryConsents"/> (GET <c>/api/admin/privacy/consents/summary</c>: How many users granted or withdrew each purpose.)</summary>
public sealed class SummaryQueryHandlerConsents(ConsentService consents) : IQueryHandlerCqrs<SummaryQueryConsents, IReadOnlyList<ConsentSummaryViewContracts>>
{
    public async Task<IReadOnlyList<ConsentSummaryViewContracts>> HandleAsync(SummaryQueryConsents query, CancellationToken ct)
    {
        return await consents.SummaryAsync(ct);
    }
}
