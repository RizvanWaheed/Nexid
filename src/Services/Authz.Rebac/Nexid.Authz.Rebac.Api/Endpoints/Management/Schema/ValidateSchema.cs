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

/// <summary>POST <c>/v1/rebac/schema/validate</c>: Check a schema and the relationships it would invalidate</summary>
public sealed class ValidateSchema : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapPost("/schema/validate", (SchemaInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new ValidateSchemaQuerySchema(input), ct))
            .WithName("rebac.schema.validate")
            .WithSummary("Check a schema and the relationships it would invalidate");
}
