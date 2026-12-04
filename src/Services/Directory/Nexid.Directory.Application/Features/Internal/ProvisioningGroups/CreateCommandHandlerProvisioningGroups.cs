using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Internal.ProvisioningGroups;

/// <summary>Handles <see cref="CreateCommandProvisioningGroups"/> (POST <c>/internal/provisioning/groups</c>: Create group (SCIM)).</summary>
public sealed class CreateCommandHandlerProvisioningGroups(ProvisioningService svc) : ICommandHandlerCqrs<CreateCommandProvisioningGroups, ProvisionedGroupContracts>
{
    public Task<ProvisionedGroupContracts> HandleAsync(CreateCommandProvisioningGroups command, CancellationToken ct)
    {
        var r = command.R;
        return svc.CreateGroupAsync(r, ct);
    }
}
