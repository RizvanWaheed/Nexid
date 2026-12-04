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

/// <summary>POST <c>/v1/rebac/tuples/delete</c>: Delete relationships matching a filter</summary>
public sealed class DeleteTuples : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapPost("/tuples/delete", (DeleteTuplesInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.SendAsync(new DeleteTuplesCommandTuples(input), ct))
            .WithName("rebac.tuples.delete")
            .WithSummary("Delete relationships matching a filter");
}
