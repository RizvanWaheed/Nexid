using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;
using Nexid.Protocol.Scim.Application.Services;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimUsers;

/// <summary>Handles <see cref="ListQueryScimUsers"/> (GET <c>/scim/v2/{tenant}/Users</c>: List or filter users).</summary>
public sealed class ListQueryHandlerScimUsers(ScimResourceService svc) : IQueryHandlerCqrs<ListQueryScimUsers, JsonObject>
{
    public Task<JsonObject> HandleAsync(ListQueryScimUsers query, CancellationToken ct) => svc.ListUsersAsync(query.Caller, query.Filter, query.StartIndex, query.Count, ct);
}
