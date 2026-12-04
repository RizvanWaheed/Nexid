using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;
using Nexid.Protocol.Scim.Application.Services;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimUsers;

/// <summary>Handles <see cref="PatchCommandScimUsers"/> (PATCH <c>/scim/v2/{tenant}/Users/{id}</c>: Patch user).</summary>
public sealed class PatchCommandHandlerScimUsers(ScimResourceService svc) : ICommandHandlerCqrs<PatchCommandScimUsers, ProvisionedUserContracts>
{
    public Task<ProvisionedUserContracts> HandleAsync(PatchCommandScimUsers command, CancellationToken ct) => svc.PatchUserAsync(command.Caller, command.Id, command.Body, ct);
}
