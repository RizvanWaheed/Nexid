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

namespace Nexid.Authz.Groups.Api.Endpoints.Management.Groups;

/// <summary>GET <c>/v1/groups</c>: List groups</summary>
public sealed class ListGroups : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("", (string? search, string? cursor, int? limit, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new ListGroupsQueryGroups(search, cursor, limit ?? 100), ct))
            .WithName("groups.list")
            .WithSummary("List groups");
}
