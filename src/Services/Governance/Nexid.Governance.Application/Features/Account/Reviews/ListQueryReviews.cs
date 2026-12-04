using Nexid.Common.Cqrs;
using Nexid.Governance.Application.Contracts;

namespace Nexid.Governance.Application.Features.Account.Reviews;

/// <summary>GET <c>/api/account/reviews</c>: List review items assigned to me.</summary>
public sealed record ListQueryReviews : IQueryCqrs<IEnumerable<MyReviewItemViewContracts>>;
