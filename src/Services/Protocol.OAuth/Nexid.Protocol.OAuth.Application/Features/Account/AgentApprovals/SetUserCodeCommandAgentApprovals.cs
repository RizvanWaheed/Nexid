using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Account.AgentApprovals;

/// <summary>PUT <c>/api/account/agent-approvals/user-code</c>: Set the CIBA user code.</summary>
public sealed record SetUserCodeCommandAgentApprovals(CibaUserCodeInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
