using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Account.AgentApprovals;

/// <summary>GET <c>/api/account/agent-approvals/user-code</c>: Whether the user has set a CIBA user code.</summary>
public sealed record GetUserCodeQueryAgentApprovals() : IQueryCqrs<CibaUserCodeViewContracts>;
