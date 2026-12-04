using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Rebac.Application.Contracts;
using Nexid.Authz.Rebac.Application.Features.Check;
using Nexid.Authz.Rebac.Application.Features.Queries;
using Nexid.Authz.Rebac.Application.Features.Schema;
using Nexid.Authz.Rebac.Application.Features.Tuples;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Rebac.Api.Endpoints.Check;

/// <summary>POST <c>/v1/rebac/evaluate</c>: AuthZEN-shaped evaluation with ReBAC only</summary>
public sealed class EvaluateCheck : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Check()
            .MapPost("/evaluate", (EngineCheckRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new CheckQueryCheck(request), ct))
            .WithName("rebac.evaluate")
            .WithSummary("AuthZEN-shaped evaluation with ReBAC only");
}
