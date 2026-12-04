using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimUsers;

/// <summary>PUT <c>/scim/v2/{tenant}/Users/{id}</c>: Replace user.</summary>
public sealed record UpdateCommandScimUsers(ScimCallerContracts Caller, Guid Id, JsonObject Body) : ICommandCqrs<ProvisionedUserContracts>;
