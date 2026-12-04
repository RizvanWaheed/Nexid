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

/// <summary>DELETE <c>/v1/groups/{name}/members/{member}</c>: Remove a member</summary>
public sealed class RemoveMembers : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapDelete("/{name}/members/{member}", (string name, string member, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.SendAsync(new RemoveMemberCommandMembers(name, member), ct).ToHttpResultAsync())
            .WithName("groups.members.remove")
            .WithSummary("Remove a member");
}
