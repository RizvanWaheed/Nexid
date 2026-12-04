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

namespace Nexid.Authz.Groups.Api.Endpoints.Management.Grants;

/// <summary>GET <c>/v1/groups/grants</c>: List grants by group or matching permission</summary>
public sealed class ListGrants : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/grants", (string? group, string? permission, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new ListGrantsQueryGrants(group, permission), ct))
            .WithName("groups.grants.list")
            .WithSummary("List grants by group or matching permission");
}
