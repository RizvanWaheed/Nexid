using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Governance.Application.Services;

namespace Nexid.Governance.Application.Features.Admin.Reviews;

/// <summary>Handles <see cref="DecideItemCommandReviews"/> (POST <c>/api/admin/reviews/items/{itemId:guid}</c>: Decide a review item).</summary>
public sealed class DecideItemCommandHandlerReviews(ICurrentUserSecurity me, AccessReviewService reviews) : ICommandHandlerCqrs<DecideItemCommandReviews, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DecideItemCommandReviews command, CancellationToken ct)
    {
        var itemId = command.ItemId;
        var input = command.Input;
        await reviews.DecideAsync(itemId, me.UserId, me.IsTenantAdmin, input.Decision, input.Comment, ct);
        return OutcomeCqrs.NoContent();
    }
}
