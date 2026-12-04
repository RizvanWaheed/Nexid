using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Internal.ProvisioningUsers;

/// <summary>Handles <see cref="CreateCommandProvisioningUsers"/> (POST <c>/internal/provisioning/users</c>: Create user (SCIM)).</summary>
public sealed class CreateCommandHandlerProvisioningUsers(ProvisioningService svc) : ICommandHandlerCqrs<CreateCommandProvisioningUsers, ProvisionedUserContracts>
{
    public Task<ProvisionedUserContracts> HandleAsync(CreateCommandProvisioningUsers command, CancellationToken ct)
    {
        var r = command.R;
        return svc.CreateUserAsync(r, ct);
    }
}
