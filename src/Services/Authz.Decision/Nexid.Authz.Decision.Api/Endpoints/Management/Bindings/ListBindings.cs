using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Decision.Application.Contracts;
using Nexid.Authz.Decision.Application.Features.Bindings;
using Nexid.Authz.Decision.Application.Features.Evaluation;
using Nexid.Authz.Decision.Application.Features.Log;
using Nexid.Authz.Decision.Application.Features.Settings;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Decision.Api.Endpoints.Management.Bindings;

/// <summary>GET <c>/v1/decision/bindings</c>: All bindings</summary>
public sealed class ListBindings : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/bindings", (IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new ListBindingsQueryBindings(), ct))
            .WithName("decision.bindings.list")
            .WithSummary("All bindings");
}
