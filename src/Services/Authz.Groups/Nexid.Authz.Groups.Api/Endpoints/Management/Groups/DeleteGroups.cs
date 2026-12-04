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

/// <summary>DELETE <c>/v1/groups/{name}</c>: Delete a group with its memberships and grants</summary>
public sealed class DeleteGroups : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapDelete("/{name}", (string name, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.SendAsync(new DeleteGroupCommandGroups(name), ct).ToHttpResultAsync())
            .WithName("groups.delete")
            .WithSummary("Delete a group with its memberships and grants");
}
