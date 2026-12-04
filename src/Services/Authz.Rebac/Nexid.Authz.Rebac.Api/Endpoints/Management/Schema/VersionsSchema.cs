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

/// <summary>GET <c>/v1/rebac/schema/versions</c>: Schema versions</summary>
public sealed class VersionsSchema : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/schema/versions", (IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new ListSchemaVersionsQuerySchema(), ct))
            .WithName("rebac.schema.versions")
            .WithSummary("Schema versions");
}
