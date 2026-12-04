using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;
using Nexid.Protocol.Scim.Application.Services;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimSchemas;

/// <summary>Handles <see cref="SchemasQueryScimSchemas"/> (GET <c>/scim/v2/{tenant}/Schemas</c>: Schemas).</summary>
public sealed class SchemasQueryHandlerScimSchemas : IQueryHandlerCqrs<SchemasQueryScimSchemas, JsonObject>
{
    public Task<JsonObject> HandleAsync(SchemasQueryScimSchemas query, CancellationToken ct) => Task.FromResult(ScimDiscoveryServices.Schemas(query.BaseUrl));
}
