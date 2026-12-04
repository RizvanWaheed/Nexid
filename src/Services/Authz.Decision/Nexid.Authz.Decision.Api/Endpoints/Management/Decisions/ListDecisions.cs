using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Decision.Application.Contracts;
using Nexid.Authz.Decision.Application.Features.Bindings;
using Nexid.Authz.Decision.Application.Features.Evaluation;
using Nexid.Authz.Decision.Application.Features.Log;
using Nexid.Authz.Decision.Application.Features.Settings;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Decision.Api.Endpoints.Management.Decisions;

/// <summary>GET <c>/v1/decision/decisions</c>: Decision log, newest first</summary>
public sealed class ListDecisions : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/decisions", (string? subject, string? resource, string? action, bool? allowed, DateTimeOffset? from, DateTimeOffset? to, string? cursor, int? limit, IDispatcherCqrs dispatcher, CancellationToken ct) =>
                dispatcher.QueryAsync(new ListDecisionsQueryLog(new DecisionLogFilterContracts(subject, resource, action, allowed, from, to), cursor, limit ?? 50), ct))
            .WithName("decision.log.list")
            .WithSummary("Decision log, newest first");
}
