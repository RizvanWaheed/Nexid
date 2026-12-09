namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <summary>An API resource (RFC 8707) as an administrator defines it.</summary>
/// <param name="Identifier">Absolute https URI (or URN) clients send as <c>resource=</c>; it becomes the token audience.</param>
/// <param name="Scopes">Scopes the API accepts; a token for it carries only these (plus <c>openid</c>, <c>offline_access</c>).</param>
/// <param name="DocumentationUrl">RFC 9728 metadata: <c>resource_documentation</c>; likewise <c>resource_policy_uri</c>, <c>resource_tos_uri</c>.</param>
public sealed record ApiResourceInputContracts(string Identifier, string Name, string? Description, List<string>? Scopes, bool Enabled = true,
    string? DocumentationUrl = null, string? PolicyUrl = null, string? TermsUrl = null, bool DynamicClients = false);
