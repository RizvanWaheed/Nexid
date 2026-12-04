using System.Text;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Privacy.Application.Services;

namespace Nexid.Privacy.Application.Features.Admin.PrivacyRequests;

/// <summary>Handles <see cref="StartCommandPrivacyRequests"/> (POST <c>/api/admin/privacy/requests/{id:guid}/start</c>: Start processing a privacy request).</summary>
public sealed class StartCommandHandlerPrivacyRequests(ICurrentUserSecurity me, DsarService dsar) : ICommandHandlerCqrs<StartCommandPrivacyRequests, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(StartCommandPrivacyRequests command, CancellationToken ct)
    {
        var id = command.Id;
        await dsar.StartAsync(id, me.UserId, ct);
        return OutcomeCqrs.NoContent();
    }
}
