using Nexid.Common.Cqrs;
using Nexid.Governance.Application.Contracts;

namespace Nexid.Governance.Application.Features.Admin.Reviews;

/// <summary>GET <c>/api/admin/reviews</c>: List access review campaigns.</summary>
public sealed record ListQueryReviews : IQueryCqrs<IEnumerable<CampaignListItemContracts>>;
