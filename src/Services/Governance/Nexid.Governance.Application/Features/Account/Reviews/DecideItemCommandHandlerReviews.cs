using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Governance.Application.Services;

namespace Nexid.Governance.Application.Features.Account.Reviews;

/// <summary>Handles <see cref="DecideItemCommandReviews"/> (POST <c>/api/account/reviews/items/{id:guid}</c>: Decide a review item).</summary>
public sealed class DecideItemCommandHandlerReviews(ICurrentUserSecurity me, AccessReviewService reviews) : ICommandHandlerCqrs<DecideItemCommandReviews, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DecideItemCommandReviews command, CancellationToken ct)
    {
        var id = command.Id;
        var input = command.Input;
        await reviews.DecideAsync(id, me.UserId, me.IsTenantAdmin, input.Decision, input.Comment, ct);
        return OutcomeCqrs.NoContent();
    }
}
