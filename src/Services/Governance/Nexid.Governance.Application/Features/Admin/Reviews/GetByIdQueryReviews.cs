using Nexid.Common.Cqrs;
using Nexid.Governance.Application.Contracts;

namespace Nexid.Governance.Application.Features.Admin.Reviews;

/// <summary>GET <c>/api/admin/reviews/{id:guid}</c>: Get access review campaign.</summary>
public sealed record GetByIdQueryReviews(Guid Id) : IQueryCqrs<CampaignDetailViewContracts>;
