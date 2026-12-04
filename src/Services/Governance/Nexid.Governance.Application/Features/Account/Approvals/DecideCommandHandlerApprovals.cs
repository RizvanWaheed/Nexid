using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Governance.Application.Services;

namespace Nexid.Governance.Application.Features.Account.Approvals;

/// <summary>Handles <see cref="DecideCommandApprovals"/> (POST <c>/api/account/approvals/{id:guid}</c>: Approve or reject a request).</summary>
public sealed class DecideCommandHandlerApprovals(ICurrentUserSecurity me, AccessRequestService service) : ICommandHandlerCqrs<DecideCommandApprovals, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DecideCommandApprovals command, CancellationToken ct)
    {
        var id = command.Id;
        var input = command.Input;
        await service.DecideAsync(id, me.UserId, me.IsTenantAdmin, input.Approve, input.Comment, ct);
        return OutcomeCqrs.NoContent();
    }
}
