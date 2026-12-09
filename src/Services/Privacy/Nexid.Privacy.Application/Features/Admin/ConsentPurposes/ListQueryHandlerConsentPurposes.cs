using Nexid.Auth.Security;
using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Services;

namespace Nexid.Privacy.Application.Features.Admin.ConsentPurposes;

/// <summary>Handles <see cref="ListQueryConsentPurposes"/> (GET <c>/api/admin/privacy/purposes</c>: Processing purposes.)</summary>
public sealed class ListQueryHandlerConsentPurposes(ConsentService consents) : IQueryHandlerCqrs<ListQueryConsentPurposes, IReadOnlyList<ConsentPurposeViewContracts>>
{
    public async Task<IReadOnlyList<ConsentPurposeViewContracts>> HandleAsync(ListQueryConsentPurposes query, CancellationToken ct)
    {
        return await consents.PurposesAsync(query.IncludeRetired == true, ct);
    }
}
