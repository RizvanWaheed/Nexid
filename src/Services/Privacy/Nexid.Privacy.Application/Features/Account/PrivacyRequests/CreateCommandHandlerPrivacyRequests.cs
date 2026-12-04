using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Privacy.Application.Services;
using Nexid.Auth.SharedKernel;

namespace Nexid.Privacy.Application.Features.Account.PrivacyRequests;

/// <summary>Handles <see cref="CreateCommandPrivacyRequests"/> (POST <c>/api/account/privacy/requests</c>: Submit a privacy request).</summary>
public sealed class CreateCommandHandlerPrivacyRequests(ICurrentUserSecurity me, IDirectoryClientClientContracts directory, DsarService dsar) : ICommandHandlerCqrs<CreateCommandPrivacyRequests, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateCommandPrivacyRequests command, CancellationToken ct)
    {
        var input = command.Input;
        var user = await directory.GetUserAsync(me.UserId, ct) ?? throw new UnauthorizedExceptionDomain("Account not found.");
        var request = await dsar.SubmitAsync(user.Id, user.Email ?? user.UserName, input.Type, input.Details, "self-service", ct);
        return OutcomeCqrs.Created($"/api/account/privacy/requests/{request.Id}", new { request.Id, request.Status, request.DueAt });
    }
}
