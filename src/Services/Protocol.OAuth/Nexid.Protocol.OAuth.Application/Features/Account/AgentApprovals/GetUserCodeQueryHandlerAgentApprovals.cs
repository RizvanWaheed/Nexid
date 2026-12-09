using Nexid.Auth.Security;
using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Account.AgentApprovals;

/// <summary>Handles <see cref="GetUserCodeQueryAgentApprovals"/> (GET <c>/api/account/agent-approvals/user-code</c>: Whether the user has set a CIBA user code).</summary>
public sealed class GetUserCodeQueryHandlerAgentApprovals(CibaService ciba, ICurrentUserSecurity user) : IQueryHandlerCqrs<GetUserCodeQueryAgentApprovals, CibaUserCodeViewContracts>
{
    public async Task<CibaUserCodeViewContracts> HandleAsync(GetUserCodeQueryAgentApprovals query, CancellationToken ct)
    {
        return await ciba.GetUserCodeAsync(user.UserId, ct);
    }
}
