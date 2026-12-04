using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Services;

namespace Nexid.Protocol.Scim.Application.Features.Admin.ScimClients;

/// <summary>Handles <see cref="DeleteCommandScimClients"/> (DELETE <c>/api/admin/scim/clients/{id:guid}</c>: Delete SCIM client).</summary>
public sealed class DeleteCommandHandlerScimClients(ScimClientService svc) : ICommandHandlerCqrs<DeleteCommandScimClients, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteCommandScimClients command, CancellationToken ct)
    {
        var id = command.Id;
        await svc.DeleteAsync(id, ct);
        return OutcomeCqrs.NoContent();
    }
}
