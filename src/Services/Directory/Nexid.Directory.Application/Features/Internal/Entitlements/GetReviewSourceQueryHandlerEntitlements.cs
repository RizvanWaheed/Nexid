using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Internal.Entitlements;

/// <summary>Handles <see cref="GetReviewSourceQueryEntitlements"/> (GET <c>/internal/entitlements/review-source</c>: Get review source).</summary>
public sealed class GetReviewSourceQueryHandlerEntitlements(EntitlementService entitlements) : IQueryHandlerCqrs<GetReviewSourceQueryEntitlements, List<ReviewSourceItemContracts>>
{
    public Task<List<ReviewSourceItemContracts>> HandleAsync(GetReviewSourceQueryEntitlements query, CancellationToken ct)
    {
        var applicationId = query.ApplicationId;
        var groupId = query.GroupId;
        return entitlements.GetReviewSourceAsync(applicationId, groupId, ct);
    }
}
