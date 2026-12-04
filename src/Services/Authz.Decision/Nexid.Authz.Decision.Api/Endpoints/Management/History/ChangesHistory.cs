using Nexid.Authz.Contracts;
using Nexid.Authz.Hosting;
using Nexid.Authz.Decision.Application.Contracts;
using Nexid.Authz.Decision.Application.Features.Bindings;
using Nexid.Authz.Decision.Application.Features.Evaluation;
using Nexid.Authz.Decision.Application.Features.Log;
using Nexid.Authz.Decision.Application.Features.Settings;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Decision.Api.Endpoints.Management.History;

/// <summary>GET <c>/v1/decision/changes</c>: Configuration changes after a revision</summary>
public sealed class ChangesHistory : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapChanges()
            .WithName("decision.changes")
            .WithSummary("Configuration changes after a revision");
}
