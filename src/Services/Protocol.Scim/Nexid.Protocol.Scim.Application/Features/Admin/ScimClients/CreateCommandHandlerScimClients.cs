using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Services;

namespace Nexid.Protocol.Scim.Application.Features.Admin.ScimClients;

/// <summary>Handles <see cref="CreateCommandScimClients"/> (POST <c>/api/admin/scim/clients</c>: Create SCIM client and token).</summary>
public sealed class CreateCommandHandlerScimClients(IOptions<NexidOptions> o, ScimClientService svc) : ICommandHandlerCqrs<CreateCommandScimClients, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateCommandScimClients command, CancellationToken ct)
    {
        var input = command.Input;
        var created = await svc.CreateAsync(input, o.Value.PublicOriginUri, ct);
        return OutcomeCqrs.Created($"/api/admin/scim/clients/{created.Client.Id}", created);
    }
}
