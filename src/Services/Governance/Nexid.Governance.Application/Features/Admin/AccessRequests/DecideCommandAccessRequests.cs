using Nexid.Common.Cqrs;
using Nexid.Governance.Application.Contracts;

namespace Nexid.Governance.Application.Features.Admin.AccessRequests;

/// <summary>POST <c>/api/admin/access-requests/{id:guid}/decision</c>: Approve or reject an access request.</summary>
public sealed record DecideCommandAccessRequests(Guid Id, DecisionInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
