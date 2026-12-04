using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;
using Nexid.Protocol.Scim.Application.Services;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimGroups;

/// <summary>Handles <see cref="PatchCommandScimGroups"/> (PATCH <c>/scim/v2/{tenant}/Groups/{id}</c>: Patch group).</summary>
public sealed class PatchCommandHandlerScimGroups(ScimResourceService svc) : ICommandHandlerCqrs<PatchCommandScimGroups, ProvisionedGroupContracts>
{
    public Task<ProvisionedGroupContracts> HandleAsync(PatchCommandScimGroups command, CancellationToken ct) => svc.PatchGroupAsync(command.Caller, command.Id, command.Body, ct);
}
