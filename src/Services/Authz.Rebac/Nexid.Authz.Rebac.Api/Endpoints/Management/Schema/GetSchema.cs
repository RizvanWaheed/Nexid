using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Rebac.Application.Contracts;
using Nexid.Authz.Rebac.Application.Features.Check;
using Nexid.Authz.Rebac.Application.Features.Queries;
using Nexid.Authz.Rebac.Application.Features.Schema;
using Nexid.Authz.Rebac.Application.Features.Tuples;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Rebac.Api.Endpoints.Management.Schema;

/// <summary>GET <c>/v1/rebac/schema</c>: The schema in force</summary>
public sealed class GetSchema : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/schema", (IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new GetSchemaQuerySchema(), ct).OkOrNotFoundAsync())
            .WithName("rebac.schema.get")
            .WithSummary("The schema in force");
}
