using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Internal.ProvisioningUsers;

/// <summary>Handles <see cref="DeleteCommandProvisioningUsers"/> (POST <c>/internal/provisioning/users/{id:guid}/delete</c>: Delete user (SCIM)).</summary>
public sealed class DeleteCommandHandlerProvisioningUsers(ProvisioningService svc) : ICommandHandlerCqrs<DeleteCommandProvisioningUsers, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteCommandProvisioningUsers command, CancellationToken ct)
    {
        var id = command.Id;
        await svc.DeleteUserAsync(id, ct);
        return OutcomeCqrs.NoContent();
    }
}
