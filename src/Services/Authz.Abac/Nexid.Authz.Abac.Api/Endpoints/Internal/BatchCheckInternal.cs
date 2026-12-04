using Nexid.Authz.Abac.Application.Contracts;
using Nexid.Authz.Abac.Application.Features.Attributes;
using Nexid.Authz.Abac.Application.Features.Check;
using Nexid.Authz.Abac.Application.Features.Policies;
using Nexid.Authz.Abac.Application.Features.Settings;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Abac.Api.Endpoints.Internal;

/// <summary>POST <c>/internal/v1/check/batch</c>: Engine batch check</summary>
public sealed class BatchCheckInternal : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Internal()
            .MapPost("/check/batch", (EngineBatchRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new BatchCheckQueryCheck(request), ct))
            .WithName("abac.internal.check.batch")
            .WithSummary("Engine batch check");
}
