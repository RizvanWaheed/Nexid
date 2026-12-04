using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Governance.Application.Services;

namespace Nexid.Governance.Application.Features.Account.AccessRequests;

/// <summary>Handles <see cref="CancelCommandAccessRequests"/> (POST <c>/api/account/access-requests/{id:guid}/cancel</c>: Cancel access request).</summary>
public sealed class CancelCommandHandlerAccessRequests(ICurrentUserSecurity me, AccessRequestService service) : ICommandHandlerCqrs<CancelCommandAccessRequests, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CancelCommandAccessRequests command, CancellationToken ct)
    {
        var id = command.Id;
        await service.CancelAsync(id, me.UserId, ct);
        return OutcomeCqrs.NoContent();
    }
}
