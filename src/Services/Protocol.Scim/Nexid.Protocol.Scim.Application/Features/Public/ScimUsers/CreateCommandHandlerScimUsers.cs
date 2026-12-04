using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;
using Nexid.Protocol.Scim.Application.Services;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimUsers;

/// <summary>Handles <see cref="CreateCommandScimUsers"/> (POST <c>/scim/v2/{tenant}/Users</c>: Create user).</summary>
public sealed class CreateCommandHandlerScimUsers(ScimResourceService svc) : ICommandHandlerCqrs<CreateCommandScimUsers, ProvisionedUserContracts>
{
    public Task<ProvisionedUserContracts> HandleAsync(CreateCommandScimUsers command, CancellationToken ct) => svc.CreateUserAsync(command.Caller, command.Body, ct);
}
