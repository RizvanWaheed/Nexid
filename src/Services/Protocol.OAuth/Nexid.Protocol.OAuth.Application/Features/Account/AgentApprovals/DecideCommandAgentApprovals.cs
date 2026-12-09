using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Account.AgentApprovals;

/// <summary>POST <c>/api/account/agent-approvals/{id}</c>: Approve or deny a request.</summary>
public sealed record DecideCommandAgentApprovals(Guid Id, CibaDecisionInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
