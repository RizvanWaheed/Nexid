using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;
using Nexid.Protocol.Scim.Application.Services;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimSchemas;

/// <summary>Handles <see cref="ResourceTypesQueryScimSchemas"/> (GET <c>/scim/v2/{tenant}/ResourceTypes</c>: Resource types).</summary>
public sealed class ResourceTypesQueryHandlerScimSchemas : IQueryHandlerCqrs<ResourceTypesQueryScimSchemas, JsonObject>
{
    public Task<JsonObject> HandleAsync(ResourceTypesQueryScimSchemas query, CancellationToken ct) => Task.FromResult(ScimDiscoveryServices.ResourceTypes(query.BaseUrl));
}
