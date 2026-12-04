using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Services;

namespace Nexid.Protocol.Scim.Application.Features.Admin.ScimClients;

/// <summary>Handles <see cref="DisableCommandScimClients"/> (POST <c>/api/admin/scim/clients/{id:guid}/disable</c>: Disable SCIM client).</summary>
public sealed class DisableCommandHandlerScimClients(ScimClientService svc) : ICommandHandlerCqrs<DisableCommandScimClients, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DisableCommandScimClients command, CancellationToken ct)
    {
        var id = command.Id;
        await svc.SetEnabledAsync(id, false, ct);
        return OutcomeCqrs.NoContent();
    }
}
