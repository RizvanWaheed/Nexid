using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Internal.ProvisioningGroups;

/// <summary>Handles <see cref="AddMemberCommandProvisioningGroups"/> (POST <c>/internal/provisioning/groups/{id:guid}/members</c>: Add member to group).</summary>
public sealed class AddMemberCommandHandlerProvisioningGroups(ProvisioningService svc) : ICommandHandlerCqrs<AddMemberCommandProvisioningGroups, ProvisionedGroupContracts>
{
    public Task<ProvisionedGroupContracts> HandleAsync(AddMemberCommandProvisioningGroups command, CancellationToken ct)
    {
        var id = command.Id;
        var c = command.C;
        return svc.ChangeMembersAsync(id, c, ct);
    }
}
