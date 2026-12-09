using Nexid.Auth.Security;
using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Account.AgentApprovals;

/// <summary>Handles <see cref="RemoveUserCodeCommandAgentApprovals"/> (DELETE <c>/api/account/agent-approvals/user-code</c>: Remove the CIBA user code).</summary>
public sealed class RemoveUserCodeCommandHandlerAgentApprovals(CibaService ciba, ICurrentUserSecurity user) : ICommandHandlerCqrs<RemoveUserCodeCommandAgentApprovals, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RemoveUserCodeCommandAgentApprovals command, CancellationToken ct)
    {
        await ciba.RemoveUserCodeAsync(user.UserId, ct);
        return OutcomeCqrs.NoContent();
    }
}
