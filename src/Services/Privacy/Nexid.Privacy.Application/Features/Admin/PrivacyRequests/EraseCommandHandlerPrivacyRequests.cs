using System.Text;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Services;

namespace Nexid.Privacy.Application.Features.Admin.PrivacyRequests;

/// <summary>Handles <see cref="EraseCommandPrivacyRequests"/> (POST <c>/api/admin/privacy/requests/{id:guid}/erase</c>: Erase the subject's personal data).</summary>
public sealed class EraseCommandHandlerPrivacyRequests(ICurrentUserSecurity me, DsarService dsar) : ICommandHandlerCqrs<EraseCommandPrivacyRequests, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(EraseCommandPrivacyRequests command, CancellationToken ct)
    {
        var id = command.Id;
        var r = await dsar.RequestErasureAsync(id, me.UserId, ct);
        return OutcomeCqrs.Accepted($"/api/admin/privacy/requests/{id}", new DsarStatusResponseContracts(r.Id, r.Status, r.CompletedAt));
    }
}
