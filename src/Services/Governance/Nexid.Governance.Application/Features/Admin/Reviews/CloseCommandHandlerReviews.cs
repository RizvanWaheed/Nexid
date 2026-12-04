using Nexid.Common.Cqrs;
using Nexid.Governance.Application.Contracts;
using Nexid.Governance.Application.Services;

namespace Nexid.Governance.Application.Features.Admin.Reviews;

/// <summary>Handles <see cref="CloseCommandReviews"/> (POST <c>/api/admin/reviews/{id:guid}/close</c>: Close a review campaign).</summary>
public sealed class CloseCommandHandlerReviews(AccessReviewService reviews) : ICommandHandlerCqrs<CloseCommandReviews, RevokedCountResponseContracts>
{
    public async Task<RevokedCountResponseContracts> HandleAsync(CloseCommandReviews command, CancellationToken ct)
    {
        var id = command.Id;
        return new RevokedCountResponseContracts(await reviews.CloseAsync(id, ct));
    }
}
