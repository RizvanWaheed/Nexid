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

/// <summary>PUT <c>/v1/groups/{name}</c>: Update a group's display name, description or rule</summary>
public sealed class UpdateGroups : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapPut("/{name}", (string name, GroupInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.SendAsync(new UpdateGroupCommandGroups(name, input), ct).ToHttpResultAsync())
            .WithName("groups.update")
            .WithSummary("Update a group's display name, description or rule");
}
