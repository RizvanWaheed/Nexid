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

/// <summary>POST <c>/access/v1/evaluations</c>: Access evaluations (batch)</summary>
public sealed class EvaluationsAuthZen : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.AuthZen()
            .MapPost("/evaluations", (EvaluationsRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new EvaluationsQueryEvaluation(request), ct))
            .WithName("authzen.evaluations")
            .WithSummary("Access evaluations (batch)");
}
