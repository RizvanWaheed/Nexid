using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Rebac.Application.Contracts;
using Nexid.Authz.Rebac.Application.Features.Check;
using Nexid.Authz.Rebac.Application.Features.Queries;
using Nexid.Authz.Rebac.Application.Features.Schema;
using Nexid.Authz.Rebac.Application.Features.Tuples;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Rebac.Api.Endpoints.Internal;

/// <summary>POST <c>/internal/v1/check/batch</c>: Engine batch check</summary>
public sealed class BatchCheckInternal : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Internal()
            .MapPost("/check/batch", (EngineBatchRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new BatchCheckQueryCheck(request), ct))
            .WithName("rebac.internal.check.batch")
            .WithSummary("Engine batch check");
}
