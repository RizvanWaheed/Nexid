using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Internal.ProvisioningUsers;

/// <summary>Handles <see cref="ReplaceCommandProvisioningUsers"/> (POST <c>/internal/provisioning/users/{id:guid}/replace</c>: Replace user (SCIM)).</summary>
public sealed class ReplaceCommandHandlerProvisioningUsers(ProvisioningService svc) : ICommandHandlerCqrs<ReplaceCommandProvisioningUsers, ProvisionedUserContracts>
{
    public Task<ProvisionedUserContracts> HandleAsync(ReplaceCommandProvisioningUsers command, CancellationToken ct)
    {
        var id = command.Id;
        var r = command.R;
        return svc.ReplaceUserAsync(id, r, ct);
    }
}
