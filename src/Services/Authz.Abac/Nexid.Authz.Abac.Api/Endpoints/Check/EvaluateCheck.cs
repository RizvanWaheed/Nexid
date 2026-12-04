using Nexid.Authz.Abac.Application.Contracts;
using Nexid.Authz.Abac.Application.Features.Attributes;
using Nexid.Authz.Abac.Application.Features.Check;
using Nexid.Authz.Abac.Application.Features.Policies;
using Nexid.Authz.Abac.Application.Features.Settings;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Abac.Api.Endpoints.Check;

/// <summary>POST <c>/v1/abac/check</c>: Evaluate a request with ABAC policies only</summary>
public sealed class EvaluateCheck : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Check()
            .MapPost("/check", (EngineCheckRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new CheckQueryCheck(request), ct))
            .WithName("abac.check")
            .WithSummary("Evaluate a request with ABAC policies only");
}
