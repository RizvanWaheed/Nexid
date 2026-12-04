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

/// <summary>POST <c>/v1/rebac/lookup-subjects</c>: Subjects of a type that have the permission on a resource</summary>
public sealed class LookupSubjectsCheck : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Check()
            .MapPost("/lookup-subjects", (LookupSubjectsRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new LookupSubjectsQuery(request), ct))
            .WithName("rebac.lookup.subjects")
            .WithSummary("Subjects of a type that have the permission on a resource");
}
