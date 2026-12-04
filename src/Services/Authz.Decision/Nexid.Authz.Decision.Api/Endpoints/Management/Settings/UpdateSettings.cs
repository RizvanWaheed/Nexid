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

/// <summary>PUT <c>/v1/decision/settings</c>: Default engines, algorithm, log and cache</summary>
public sealed class UpdateSettings : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapPut("/settings", (DecisionSettingsInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.SendAsync(new UpdateDecisionSettingsCommandSettings(input), ct).ToHttpResultAsync())
            .WithName("decision.settings.update")
            .WithSummary("Default engines, algorithm, log and cache");
}
