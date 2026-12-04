using Nexid.Common.Cqrs;
using Nexid.Governance.Application.Contracts;

namespace Nexid.Governance.Application.Features.Account.Reviews;

/// <summary>POST <c>/api/account/reviews/items/{id:guid}</c>: Decide a review item.</summary>
public sealed record DecideItemCommandReviews(Guid Id, ItemDecisionInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
