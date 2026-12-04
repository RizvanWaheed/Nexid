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

/// <summary>DELETE <c>/v1/groups/grants/{id}</c>: Delete a grant</summary>
public sealed class DeleteGrants : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapDelete("/grants/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.SendAsync(new DeleteGrantCommandGrants(id), ct).ToHttpResultAsync())
            .WithName("groups.grants.delete")
            .WithSummary("Delete a grant");
}
