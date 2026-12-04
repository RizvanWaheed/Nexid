using Nexid.Common.Cqrs;
using Nexid.Governance.Application.Contracts;

namespace Nexid.Governance.Application.Features.Admin.Reviews;

/// <summary>POST <c>/api/admin/reviews</c>: Create an access review campaign.</summary>
public sealed record CreateCommandReviews(CampaignInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
