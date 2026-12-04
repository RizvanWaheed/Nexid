using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;
using Nexid.Protocol.Scim.Application.Services;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimGroups;

/// <summary>Handles <see cref="CreateCommandScimGroups"/> (POST <c>/scim/v2/{tenant}/Groups</c>: Create group).</summary>
public sealed class CreateCommandHandlerScimGroups(ScimResourceService svc) : ICommandHandlerCqrs<CreateCommandScimGroups, ProvisionedGroupContracts>
{
    public Task<ProvisionedGroupContracts> HandleAsync(CreateCommandScimGroups command, CancellationToken ct) => svc.CreateGroupAsync(command.Caller, command.Body, ct);
}
