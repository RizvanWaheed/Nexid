using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimUsers;

/// <summary>GET <c>/scim/v2/{tenant}/Users</c>: List or filter users.</summary>
public sealed record ListQueryScimUsers(ScimCallerContracts Caller, string? Filter, int? StartIndex, int? Count) : IQueryCqrs<JsonObject>;
