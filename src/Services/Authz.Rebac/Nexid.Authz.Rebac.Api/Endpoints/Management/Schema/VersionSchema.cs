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

/// <summary>GET <c>/v1/rebac/schema/versions/{version}</c>: One schema version</summary>
public sealed class VersionSchema : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/schema/versions/{version:int}", (int version, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new GetSchemaVersionQuerySchema(version), ct).OkOrNotFoundAsync())
            .WithName("rebac.schema.version")
            .WithSummary("One schema version");
}
