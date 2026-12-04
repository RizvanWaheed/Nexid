using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimGroups;

/// <summary>PATCH <c>/scim/v2/{tenant}/Groups/{id}</c>: Patch group.</summary>
public sealed record PatchCommandScimGroups(ScimCallerContracts Caller, Guid Id, JsonObject Body) : ICommandCqrs<ProvisionedGroupContracts>;
