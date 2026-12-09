using System.Text.Json.Serialization;

namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <summary>Client metadata (RFC 7591 §2) a client registers with, or a client ID metadata document holds.</summary>
public sealed record ClientRegistrationRequestContracts(
    [property: JsonPropertyName("redirect_uris")] List<string>? RedirectUris,
    [property: JsonPropertyName("client_name")] string? ClientName = null,
    [property: JsonPropertyName("client_uri")] string? ClientUri = null,
    [property: JsonPropertyName("logo_uri")] string? LogoUri = null,
    [property: JsonPropertyName("policy_uri")] string? PolicyUri = null,
    [property: JsonPropertyName("tos_uri")] string? TosUri = null,
    [property: JsonPropertyName("grant_types")] List<string>? GrantTypes = null,
    [property: JsonPropertyName("response_types")] List<string>? ResponseTypes = null,
    [property: JsonPropertyName("token_endpoint_auth_method")] string? TokenEndpointAuthMethod = null,
    [property: JsonPropertyName("scope")] string? Scope = null,
    [property: JsonPropertyName("software_id")] string? SoftwareId = null,
    [property: JsonPropertyName("software_version")] string? SoftwareVersion = null,
    [property: JsonPropertyName("contacts")] List<string>? Contacts = null,
    [property: JsonPropertyName("client_id")] string? ClientId = null);
