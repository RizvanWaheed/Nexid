using Nexid.Common.Cqrs;
using Nexid.Protocol.Radius.Application.Contracts;
using Nexid.Protocol.Radius.Application.Services;

namespace Nexid.Protocol.Radius.Application.Features.Admin.AppRadius;

/// <summary>Handles <see cref="RotateClientSecretCommandAppRadius"/> (POST <c>/api/admin/apps/{appId:guid}/radius/clients/{clientId:guid}/rotate-secret</c>: Rotate a RADIUS shared secret).</summary>
public sealed class RotateClientSecretCommandHandlerAppRadius(RadiusClientAdminService svc) : ICommandHandlerCqrs<RotateClientSecretCommandAppRadius, RadiusClientSavedContracts>
{
    public Task<RadiusClientSavedContracts> HandleAsync(RotateClientSecretCommandAppRadius command, CancellationToken ct)
    {
        var appId = command.AppId;
        var clientId = command.ClientId;
        return svc.RotateSecretAsync(appId, clientId, ct);
    }
}
