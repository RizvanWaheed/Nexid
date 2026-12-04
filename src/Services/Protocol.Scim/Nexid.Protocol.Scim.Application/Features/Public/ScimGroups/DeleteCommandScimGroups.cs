using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimGroups;

/// <summary>DELETE <c>/scim/v2/{tenant}/Groups/{id}</c>: Delete group.</summary>
public sealed record DeleteCommandScimGroups(ScimCallerContracts Caller, Guid Id) : ICommandCqrs<UnitCqrs>;
