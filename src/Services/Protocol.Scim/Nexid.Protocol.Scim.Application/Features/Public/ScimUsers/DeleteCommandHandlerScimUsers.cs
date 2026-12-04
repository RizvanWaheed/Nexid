using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;
using Nexid.Protocol.Scim.Application.Services;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimUsers;

/// <summary>Handles <see cref="DeleteCommandScimUsers"/> (DELETE <c>/scim/v2/{tenant}/Users/{id}</c>: Delete user).</summary>
public sealed class DeleteCommandHandlerScimUsers(ScimResourceService svc) : ICommandHandlerCqrs<DeleteCommandScimUsers, UnitCqrs>
{
    public async Task<UnitCqrs> HandleAsync(DeleteCommandScimUsers command, CancellationToken ct)
    {
        await svc.DeleteUserAsync(command.Caller, command.Id, ct);
        return UnitCqrs.Value;
    }
}
