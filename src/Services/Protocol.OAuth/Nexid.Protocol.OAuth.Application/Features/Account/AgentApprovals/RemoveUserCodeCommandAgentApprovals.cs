using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Account.AgentApprovals;

/// <summary>DELETE <c>/api/account/agent-approvals/user-code</c>: Remove the CIBA user code.</summary>
public sealed record RemoveUserCodeCommandAgentApprovals() : ICommandCqrs<OutcomeCqrs>;
