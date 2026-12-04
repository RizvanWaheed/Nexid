using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Rebac.Application.Contracts;
using Nexid.Authz.Rebac.Application.Features.Check;
using Nexid.Authz.Rebac.Application.Features.Queries;
using Nexid.Authz.Rebac.Application.Features.Schema;
using Nexid.Authz.Rebac.Application.Features.Tuples;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Rebac.Api.Endpoints.Management.Tuples;

/// <summary>POST <c>/v1/rebac/tuples</c>: Write and delete relationships atomically</summary>
public sealed class WriteTuples : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapPost("/tuples", (WriteTuplesInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.SendAsync(new WriteTuplesCommandTuples(input), ct))
            .WithName("rebac.tuples.write")
            .WithSummary("Write and delete relationships atomically");
}
