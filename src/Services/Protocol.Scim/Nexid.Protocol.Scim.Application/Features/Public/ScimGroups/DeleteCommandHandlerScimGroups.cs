using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;
using Nexid.Protocol.Scim.Application.Services;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimGroups;

/// <summary>Handles <see cref="DeleteCommandScimGroups"/> (DELETE <c>/scim/v2/{tenant}/Groups/{id}</c>: Delete group).</summary>
public sealed class DeleteCommandHandlerScimGroups(ScimResourceService svc) : ICommandHandlerCqrs<DeleteCommandScimGroups, UnitCqrs>
{
    public async Task<UnitCqrs> HandleAsync(DeleteCommandScimGroups command, CancellationToken ct)
    {
        await svc.DeleteGroupAsync(command.Caller, command.Id, ct);
        return UnitCqrs.Value;
    }
}
