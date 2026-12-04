using System.Text;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Services;

namespace Nexid.Privacy.Application.Features.Admin.PrivacyRequests;

/// <summary>Handles <see cref="FulfilAccessCommandPrivacyRequests"/> (POST <c>/api/admin/privacy/requests/{id:guid}/fulfil-access</c>: Add fulfil access to request).</summary>
public sealed class FulfilAccessCommandHandlerPrivacyRequests(ICurrentUserSecurity me, DsarService dsar) : ICommandHandlerCqrs<FulfilAccessCommandPrivacyRequests, DsarStatusResponseContracts>
{
    public async Task<DsarStatusResponseContracts> HandleAsync(FulfilAccessCommandPrivacyRequests command, CancellationToken ct)
    {
        var id = command.Id;
        var r = await dsar.FulfilAccessAsync(id, me.UserId, ct);
        return new DsarStatusResponseContracts(r.Id, r.Status, r.CompletedAt);
    }
}
