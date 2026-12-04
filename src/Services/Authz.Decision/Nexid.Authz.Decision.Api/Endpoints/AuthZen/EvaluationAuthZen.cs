using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Decision.Application.Contracts;
using Nexid.Authz.Decision.Application.Features.Bindings;
using Nexid.Authz.Decision.Application.Features.Evaluation;
using Nexid.Authz.Decision.Application.Features.Log;
using Nexid.Authz.Decision.Application.Features.Settings;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Decision.Api.Endpoints.AuthZen;

/// <summary>POST <c>/access/v1/evaluation</c>: Access evaluation</summary>
public sealed class EvaluationAuthZen : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.AuthZen()
            .MapPost("/evaluation", (EvaluationRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new EvaluateQueryEvaluation(request), ct))
            .WithName("authzen.evaluation")
            .WithSummary("Access evaluation");
}
