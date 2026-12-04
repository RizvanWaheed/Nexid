using Nexid.Common.Cqrs;
using Nexid.Governance.Application.Contracts;

namespace Nexid.Governance.Application.Features.Account.Approvals;

/// <summary>POST <c>/api/account/approvals/{id:guid}</c>: Approve or reject a request.</summary>
public sealed record DecideCommandApprovals(Guid Id, DecisionInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
