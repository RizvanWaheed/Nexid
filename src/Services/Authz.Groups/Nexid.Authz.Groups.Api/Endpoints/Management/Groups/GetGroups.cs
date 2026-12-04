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

/// <summary>GET <c>/v1/groups/{name}</c>: Get a group</summary>
public sealed class GetGroups : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/{name}", (string name, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new GetGroupQueryGroups(name), ct).OkOrNotFoundAsync())
            .WithName("groups.get")
            .WithSummary("Get a group");
}
