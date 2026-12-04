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

/// <summary>GET <c>/v1/rebac/tuples</c>: Read relationships (optionally at a revision)</summary>
public sealed class ReadTuples : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/tuples", (string objectType, string? objectId, string? relation, string? subjectType, string? subjectId, string? subjectRelation, long? atRevision, string? cursor, int? limit, IDispatcherCqrs dispatcher, CancellationToken ct) =>
                dispatcher.QueryAsync(new ReadTuplesQueryTuples(new TupleFilterContracts(objectType, objectId, relation, subjectType, subjectId, subjectRelation), atRevision, cursor, limit ?? 100), ct))
            .WithName("rebac.tuples.read")
            .WithSummary("Read relationships (optionally at a revision)");
}
