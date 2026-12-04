using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;
using Nexid.Protocol.Scim.Application.Services;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimSchemas;

/// <summary>Handles <see cref="ServiceProviderConfigQueryScimSchemas"/> (GET <c>/scim/v2/{tenant}/ServiceProviderConfig</c>: Service provider configuration).</summary>
public sealed class ServiceProviderConfigQueryHandlerScimSchemas : IQueryHandlerCqrs<ServiceProviderConfigQueryScimSchemas, JsonObject>
{
    public Task<JsonObject> HandleAsync(ServiceProviderConfigQueryScimSchemas query, CancellationToken ct) => Task.FromResult(ScimDiscoveryServices.ServiceProviderConfig(query.BaseUrl));
}
