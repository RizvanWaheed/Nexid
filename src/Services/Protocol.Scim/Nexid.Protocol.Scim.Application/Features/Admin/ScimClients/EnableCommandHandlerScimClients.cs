using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Services;

namespace Nexid.Protocol.Scim.Application.Features.Admin.ScimClients;

/// <summary>Handles <see cref="EnableCommandScimClients"/> (POST <c>/api/admin/scim/clients/{id:guid}/enable</c>: Enable SCIM client).</summary>
public sealed class EnableCommandHandlerScimClients(ScimClientService svc) : ICommandHandlerCqrs<EnableCommandScimClients, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(EnableCommandScimClients command, CancellationToken ct)
    {
        var id = command.Id;
        await svc.SetEnabledAsync(id, true, ct);
        return OutcomeCqrs.NoContent();
    }
}
