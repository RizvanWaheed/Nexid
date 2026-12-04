using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Groups.Application.Contracts;
using Nexid.Authz.Groups.Application.Features.Check;
using Nexid.Authz.Groups.Application.Features.Grants;
using Nexid.Authz.Groups.Application.Features.Groups;
using Nexid.Authz.Groups.Application.Features.Members;
using Nexid.Authz.Groups.Application.Features.Subjects;
using Nexid.Authz.Groups.Application.Features.Sync;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Groups.Api.Endpoints.Management.Members;

/// <summary>GET <c>/v1/groups/{name}/members</c>: List direct or transitive members</summary>
public sealed class ListMembers : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/{name}/members", (string name, bool? transitive, string? cursor, int? limit, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new ListMembersQueryMembers(name, transitive == true, cursor, limit ?? 100), ct))
            .WithName("groups.members.list")
            .WithSummary("List direct or transitive members");
}
