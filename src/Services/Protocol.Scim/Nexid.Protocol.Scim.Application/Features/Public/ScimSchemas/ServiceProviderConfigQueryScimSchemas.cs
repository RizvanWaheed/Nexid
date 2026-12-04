using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimSchemas;

/// <summary>GET <c>/scim/v2/{tenant}/ServiceProviderConfig</c>: Service provider configuration.</summary>
public sealed record ServiceProviderConfigQueryScimSchemas(string BaseUrl) : IQueryCqrs<JsonObject>;
