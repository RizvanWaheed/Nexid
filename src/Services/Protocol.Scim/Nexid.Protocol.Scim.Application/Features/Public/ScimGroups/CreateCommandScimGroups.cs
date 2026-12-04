using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimGroups;

/// <summary>POST <c>/scim/v2/{tenant}/Groups</c>: Create group.</summary>
public sealed record CreateCommandScimGroups(ScimCallerContracts Caller, JsonObject Body) : ICommandCqrs<ProvisionedGroupContracts>;
