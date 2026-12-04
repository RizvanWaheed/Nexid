using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimUsers;

/// <summary>POST <c>/scim/v2/{tenant}/Users</c>: Create user.</summary>
public sealed record CreateCommandScimUsers(ScimCallerContracts Caller, JsonObject Body) : ICommandCqrs<ProvisionedUserContracts>;
