using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Internal.ProvisioningGroups;

/// <summary>Handles <see cref="ReplaceCommandProvisioningGroups"/> (POST <c>/internal/provisioning/groups/{id:guid}/replace</c>: Replace group (SCIM)).</summary>
public sealed class ReplaceCommandHandlerProvisioningGroups(ProvisioningService svc) : ICommandHandlerCqrs<ReplaceCommandProvisioningGroups, ProvisionedGroupContracts>
{
    public Task<ProvisionedGroupContracts> HandleAsync(ReplaceCommandProvisioningGroups command, CancellationToken ct)
    {
        var id = command.Id;
        var r = command.R;
        return svc.ReplaceGroupAsync(id, r, ct);
    }
}
