using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Internal.ProvisioningGroups;

/// <summary>Handles <see cref="DeleteCommandProvisioningGroups"/> (POST <c>/internal/provisioning/groups/{id:guid}/delete</c>: Delete group (SCIM)).</summary>
public sealed class DeleteCommandHandlerProvisioningGroups(ProvisioningService svc) : ICommandHandlerCqrs<DeleteCommandProvisioningGroups, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteCommandProvisioningGroups command, CancellationToken ct)
    {
        var id = command.Id;
        await svc.DeleteGroupAsync(id, ct);
        return OutcomeCqrs.NoContent();
    }
}
