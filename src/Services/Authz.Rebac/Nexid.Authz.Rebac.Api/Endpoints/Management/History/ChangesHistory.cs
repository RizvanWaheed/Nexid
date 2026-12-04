using Nexid.Authz.Contracts;
using Nexid.Authz.Hosting;
using Nexid.Authz.Rebac.Application.Contracts;
using Nexid.Authz.Rebac.Application.Features.Check;
using Nexid.Authz.Rebac.Application.Features.Queries;
using Nexid.Authz.Rebac.Application.Features.Schema;
using Nexid.Authz.Rebac.Application.Features.Tuples;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Rebac.Api.Endpoints.Management.History;

/// <summary>GET <c>/v1/rebac/changes</c>: Configuration changes after a revision</summary>
public sealed class ChangesHistory : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapChanges()
            .WithName("rebac.changes")
            .WithSummary("Configuration changes after a revision");
}
