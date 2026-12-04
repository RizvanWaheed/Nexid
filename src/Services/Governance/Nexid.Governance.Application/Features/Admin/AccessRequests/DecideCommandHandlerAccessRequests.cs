using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Governance.Application.Services;

namespace Nexid.Governance.Application.Features.Admin.AccessRequests;

/// <summary>Handles <see cref="DecideCommandAccessRequests"/> (POST <c>/api/admin/access-requests/{id:guid}/decision</c>: Approve or reject an access request).</summary>
public sealed class DecideCommandHandlerAccessRequests(ICurrentUserSecurity me, AccessRequestService service) : ICommandHandlerCqrs<DecideCommandAccessRequests, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DecideCommandAccessRequests command, CancellationToken ct)
    {
        var id = command.Id;
        var input = command.Input;
        await service.DecideAsync(id, me.UserId, me.IsTenantAdmin, input.Approve, input.Comment, ct);
        return OutcomeCqrs.NoContent();
    }
}
