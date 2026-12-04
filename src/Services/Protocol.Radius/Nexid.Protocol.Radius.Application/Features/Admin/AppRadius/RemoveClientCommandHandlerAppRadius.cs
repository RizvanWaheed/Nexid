using Nexid.Common.Cqrs;
using Nexid.Protocol.Radius.Application.Services;

namespace Nexid.Protocol.Radius.Application.Features.Admin.AppRadius;

/// <summary>Handles <see cref="RemoveClientCommandAppRadius"/> (DELETE <c>/api/admin/apps/{appId:guid}/radius/clients/{clientId:guid}</c>: Delete a RADIUS client (NAS)).</summary>
public sealed class RemoveClientCommandHandlerAppRadius(RadiusClientAdminService svc) : ICommandHandlerCqrs<RemoveClientCommandAppRadius, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RemoveClientCommandAppRadius command, CancellationToken ct)
    {
        var appId = command.AppId;
        var clientId = command.ClientId;
        await svc.DeleteAsync(appId, clientId, ct);
        return OutcomeCqrs.NoContent();
    }
}
