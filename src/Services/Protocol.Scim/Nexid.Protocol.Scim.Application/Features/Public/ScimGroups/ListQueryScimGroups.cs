using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimGroups;

/// <summary>GET <c>/scim/v2/{tenant}/Groups</c>: List or filter groups.</summary>
public sealed record ListQueryScimGroups(ScimCallerContracts Caller, string? Filter, int? StartIndex, int? Count, bool IncludeMembers) : IQueryCqrs<JsonObject>;
