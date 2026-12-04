using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimUsers;

/// <summary>DELETE <c>/scim/v2/{tenant}/Users/{id}</c>: Delete user.</summary>
public sealed record DeleteCommandScimUsers(ScimCallerContracts Caller, Guid Id) : ICommandCqrs<UnitCqrs>;
