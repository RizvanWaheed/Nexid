using Nexid.Authz.Contracts;
using Nexid.Authz.Hosting;
using Nexid.Authz.Decision.Application.Contracts;
using Nexid.Authz.Decision.Application.Features.Bindings;
using Nexid.Authz.Decision.Application.Features.Evaluation;
using Nexid.Authz.Decision.Application.Features.Log;
using Nexid.Authz.Decision.Application.Features.Settings;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Decision.Api.Endpoints.Management.History;

/// <summary>GET <c>/v1/decision/revision</c>: Current revision</summary>
public sealed class RevisionHistory : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapRevision()
            .WithName("decision.revision")
            .WithSummary("Current revision");
}
