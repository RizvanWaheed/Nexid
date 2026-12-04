using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Rebac.Application.Contracts;
using Nexid.Authz.Rebac.Application.Features.Check;
using Nexid.Authz.Rebac.Application.Features.Queries;
using Nexid.Authz.Rebac.Application.Features.Schema;
using Nexid.Authz.Rebac.Application.Features.Tuples;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Rebac.Api.Endpoints.Check;

/// <summary>POST <c>/v1/rebac/expand</c>: Who is in resource#permission (one level)</summary>
public sealed class ExpandCheck : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Check()
            .MapPost("/expand", (ExpandRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new ExpandQuery(request), ct))
            .WithName("rebac.expand")
            .WithSummary("Who is in resource#permission (one level)");
}
