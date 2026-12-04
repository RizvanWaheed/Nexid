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

/// <summary>GET <c>/v1/decision/bindings/resolve</c>: The binding a request would use</summary>
public sealed class ResolveBindings : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/bindings/resolve", (string resourceType, string action, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new ResolveBindingQueryBindings(resourceType, action), ct))
            .WithName("decision.bindings.resolve")
            .WithSummary("The binding a request would use");
}
