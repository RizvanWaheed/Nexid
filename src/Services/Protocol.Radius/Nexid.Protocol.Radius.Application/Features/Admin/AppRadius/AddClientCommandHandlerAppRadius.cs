using Nexid.Common.Cqrs;
using Nexid.Protocol.Radius.Application.Services;

namespace Nexid.Protocol.Radius.Application.Features.Admin.AppRadius;

/// <summary>Handles <see cref="AddClientCommandAppRadius"/> (POST <c>/api/admin/apps/{appId:guid}/radius/clients</c>: Add a RADIUS client (NAS)).</summary>
public sealed class AddClientCommandHandlerAppRadius(RadiusClientAdminService svc) : ICommandHandlerCqrs<AddClientCommandAppRadius, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(AddClientCommandAppRadius command, CancellationToken ct)
    {
        var appId = command.AppId;
        var input = command.Input;
        return OutcomeCqrs.Created($"/api/admin/apps/{appId}/radius", await svc.CreateAsync(appId, input, ct));
    }
}
