using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;
using Nexid.Protocol.Scim.Application.Services;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimGroups;

/// <summary>Handles <see cref="UpdateCommandScimGroups"/> (PUT <c>/scim/v2/{tenant}/Groups/{id}</c>: Replace group).</summary>
public sealed class UpdateCommandHandlerScimGroups(ScimResourceService svc) : ICommandHandlerCqrs<UpdateCommandScimGroups, ProvisionedGroupContracts>
{
    public Task<ProvisionedGroupContracts> HandleAsync(UpdateCommandScimGroups command, CancellationToken ct) => svc.ReplaceGroupAsync(command.Caller, command.Id, command.Body, ct);
}
