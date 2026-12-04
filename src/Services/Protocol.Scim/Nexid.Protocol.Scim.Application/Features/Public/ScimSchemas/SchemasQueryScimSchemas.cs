using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;

namespace Nexid.Protocol.Scim.Application.Features.Public.ScimSchemas;

/// <summary>GET <c>/scim/v2/{tenant}/Schemas</c>: Schemas.</summary>
public sealed record SchemasQueryScimSchemas(string BaseUrl) : IQueryCqrs<JsonObject>;
