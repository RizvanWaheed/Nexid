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

/// <summary>GET <c>/v1/rebac/tuples/changes</c>: Relationship changes after a revision (watch)</summary>
public sealed class ChangesTuples : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/tuples/changes", (long? after, int? limit, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new TupleChangesQueryTuples(after ?? 0, limit ?? 100), ct))
            .WithName("rebac.tuples.changes")
            .WithSummary("Relationship changes after a revision (watch)");
}
