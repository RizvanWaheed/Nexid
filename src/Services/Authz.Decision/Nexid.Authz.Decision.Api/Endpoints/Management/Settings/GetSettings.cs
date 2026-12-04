using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Decision.Application.Contracts;
using Nexid.Authz.Decision.Application.Features.Bindings;
using Nexid.Authz.Decision.Application.Features.Evaluation;
using Nexid.Authz.Decision.Application.Features.Log;
using Nexid.Authz.Decision.Application.Features.Settings;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Decision.Api.Endpoints.Management.Settings;

/// <summary>GET <c>/v1/decision/settings</c>: Decision settings</summary>
public sealed class GetSettings : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/settings", (IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new GetDecisionSettingsQuerySettings(), ct))
            .WithName("decision.settings.get")
            .WithSummary("Decision settings");
}
