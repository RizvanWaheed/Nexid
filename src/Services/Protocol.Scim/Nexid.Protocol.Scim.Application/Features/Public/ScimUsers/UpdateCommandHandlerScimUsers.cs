using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;
using Nexid.Protocol.Scim.Application.Services;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimUsers;

/// <summary>Handles <see cref="UpdateCommandScimUsers"/> (PUT <c>/scim/v2/{tenant}/Users/{id}</c>: Replace user).</summary>
public sealed class UpdateCommandHandlerScimUsers(ScimResourceService svc) : ICommandHandlerCqrs<UpdateCommandScimUsers, ProvisionedUserContracts>
{
    public Task<ProvisionedUserContracts> HandleAsync(UpdateCommandScimUsers command, CancellationToken ct) => svc.ReplaceUserAsync(command.Caller, command.Id, command.Body, ct);
}
