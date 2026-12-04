using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Governance.Application.Contracts;
using Nexid.Governance.Application.Services;

namespace Nexid.Governance.Application.Features.Account.AccessRequests;

/// <summary>Handles <see cref="CreateCommandAccessRequests"/> (POST <c>/api/account/access-requests</c>: Request access).</summary>
public sealed class CreateCommandHandlerAccessRequests(ICurrentUserSecurity me, AccessRequestService service) : ICommandHandlerCqrs<CreateCommandAccessRequests, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateCommandAccessRequests command, CancellationToken ct)
    {
        var input = command.Input;
        var request = await service.SubmitAsync(me.UserId, input.AppRoleId, input.GroupId, input.Justification, input.DurationDays, ct);
        return OutcomeCqrs.Created($"/api/account/access-requests/{request.Id}", new CreatedRequestResponseContracts(request.Id, request.Status));
    }
}
