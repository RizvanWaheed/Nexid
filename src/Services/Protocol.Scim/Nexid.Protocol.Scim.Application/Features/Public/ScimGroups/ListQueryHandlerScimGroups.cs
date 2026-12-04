using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;
using Nexid.Protocol.Scim.Application.Services;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimGroups;

/// <summary>Handles <see cref="ListQueryScimGroups"/> (GET <c>/scim/v2/{tenant}/Groups</c>: List or filter groups).</summary>
public sealed class ListQueryHandlerScimGroups(ScimResourceService svc) : IQueryHandlerCqrs<ListQueryScimGroups, JsonObject>
{
    public Task<JsonObject> HandleAsync(ListQueryScimGroups query, CancellationToken ct) => svc.ListGroupsAsync(query.Caller, query.Filter, query.StartIndex, query.Count, query.IncludeMembers, ct);
}
