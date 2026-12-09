using Nexid.Auth.Security;
using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Account.AgentApprovals;

/// <summary>Handles <see cref="DecideCommandAgentApprovals"/> (POST <c>/api/account/agent-approvals/{id}</c>: Approve or deny a request).</summary>
public sealed class DecideCommandHandlerAgentApprovals(CibaService ciba, ICurrentUserSecurity user) : ICommandHandlerCqrs<DecideCommandAgentApprovals, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DecideCommandAgentApprovals command, CancellationToken ct)
    {
        await ciba.DecideByUserAsync(command.Id, user.UserId, command.Input.Approve, user.Amr, ct);
        return OutcomeCqrs.NoContent();
    }
}
