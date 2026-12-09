using Nexid.Auth.Security;
using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Account.AgentApprovals;

/// <summary>Handles <see cref="SetUserCodeCommandAgentApprovals"/> (PUT <c>/api/account/agent-approvals/user-code</c>: Set the CIBA user code).</summary>
public sealed class SetUserCodeCommandHandlerAgentApprovals(CibaService ciba, ICurrentUserSecurity user) : ICommandHandlerCqrs<SetUserCodeCommandAgentApprovals, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(SetUserCodeCommandAgentApprovals command, CancellationToken ct)
    {
        return OutcomeCqrs.Ok(await ciba.SetUserCodeAsync(user.UserId, command.Input, ct));
    }
}
