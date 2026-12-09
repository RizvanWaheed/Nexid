namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <summary>An organisation's client-registration rules.</summary>
/// <param name="Mode"><c>off</c>, <c>token</c> (initial access token required) or <c>open</c> (anonymous MCP clients, restricted).</param>
public sealed record RegistrationPolicyInputContracts(string Mode, bool ClientMetadataDocuments, List<string>? TrustedClientDomains, int UnusedClientDays);
