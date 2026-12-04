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

namespace Nexid.Authz.Groups.Api.Endpoints.Management.Sync;

/// <summary>POST <c>/v1/groups/sync</c>: Upsert groups and replace members from an identity source</summary>
public sealed class RunSync : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapPost("/sync", (SyncRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.SendAsync(new SyncCommandSync(request), ct))
            .WithName("groups.sync")
            .WithSummary("Upsert groups and replace members from an identity source");
}
