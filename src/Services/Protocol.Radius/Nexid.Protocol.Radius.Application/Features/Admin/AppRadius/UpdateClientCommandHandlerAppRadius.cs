using Nexid.Common.Cqrs;
using Nexid.Protocol.Radius.Application.Contracts;
using Nexid.Protocol.Radius.Application.Services;

namespace Nexid.Protocol.Radius.Application.Features.Admin.AppRadius;

/// <summary>Handles <see cref="UpdateClientCommandAppRadius"/> (PUT <c>/api/admin/apps/{appId:guid}/radius/clients/{clientId:guid}</c>: Update a RADIUS client (NAS)).</summary>
public sealed class UpdateClientCommandHandlerAppRadius(RadiusClientAdminService svc) : ICommandHandlerCqrs<UpdateClientCommandAppRadius, RadiusClientSavedContracts>
{
    public Task<RadiusClientSavedContracts> HandleAsync(UpdateClientCommandAppRadius command, CancellationToken ct)
    {
        var appId = command.AppId;
        var clientId = command.ClientId;
        var input = command.Input;
        return svc.UpdateAsync(appId, clientId, input, ct);
    }
}
