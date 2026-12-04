using Nexid.Authz.Contracts;
using Nexid.Authz.Hosting;
using Nexid.Authz.Groups.Application.Contracts;
using Nexid.Authz.Groups.Application.Features.Check;
using Nexid.Authz.Groups.Application.Features.Grants;
using Nexid.Authz.Groups.Application.Features.Groups;
using Nexid.Authz.Groups.Application.Features.Members;
using Nexid.Authz.Groups.Application.Features.Subjects;
using Nexid.Authz.Groups.Application.Features.Sync;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Groups.Api.Endpoints.Management.History;

/// <summary>GET <c>/v1/groups/revision</c>: Current revision</summary>
public sealed class RevisionHistory : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapRevision()
            .WithName("groups.revision")
            .WithSummary("Current revision");
}
