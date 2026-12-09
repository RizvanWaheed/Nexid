using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Account.AgentApprovals;

/// <summary>GET <c>/api/account/agent-approvals</c>: Approval requests waiting for the signed-in user.</summary>
public sealed record ListQueryAgentApprovals() : IQueryCqrs<IReadOnlyList<CibaApprovalViewContracts>>;
