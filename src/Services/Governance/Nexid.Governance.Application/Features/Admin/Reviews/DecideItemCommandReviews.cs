using Nexid.Common.Cqrs;
using Nexid.Governance.Application.Contracts;

namespace Nexid.Governance.Application.Features.Admin.Reviews;

/// <summary>POST <c>/api/admin/reviews/items/{itemId:guid}</c>: Decide a review item.</summary>
public sealed record DecideItemCommandReviews(Guid ItemId, ItemDecisionInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
