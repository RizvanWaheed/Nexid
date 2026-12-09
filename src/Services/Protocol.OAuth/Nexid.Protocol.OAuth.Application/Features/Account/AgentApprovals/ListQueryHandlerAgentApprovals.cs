using Nexid.Auth.Security;
using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Account.AgentApprovals;

/// <summary>Handles <see cref="ListQueryAgentApprovals"/> (GET <c>/api/account/agent-approvals</c>: Approval requests waiting for the signed-in user).</summary>
public sealed class ListQueryHandlerAgentApprovals(CibaService ciba, ICurrentUserSecurity user) : IQueryHandlerCqrs<ListQueryAgentApprovals, IReadOnlyList<CibaApprovalViewContracts>>
{
    public async Task<IReadOnlyList<CibaApprovalViewContracts>> HandleAsync(ListQueryAgentApprovals query, CancellationToken ct)
    {
        return await ciba.PendingAsync(user.UserId, ct);
    }
}
