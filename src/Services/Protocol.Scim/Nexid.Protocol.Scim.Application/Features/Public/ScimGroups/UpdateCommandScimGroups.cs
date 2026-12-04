using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimGroups;

/// <summary>PUT <c>/scim/v2/{tenant}/Groups/{id}</c>: Replace group.</summary>
public sealed record UpdateCommandScimGroups(ScimCallerContracts Caller, Guid Id, JsonObject Body) : ICommandCqrs<ProvisionedGroupContracts>;
