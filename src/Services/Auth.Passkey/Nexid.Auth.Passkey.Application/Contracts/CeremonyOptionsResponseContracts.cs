using System.Text.Json.Nodes;

namespace Nexid.Auth.Passkey.Application.Contracts;

/// <summary>WebAuthn options serialised by Fido2NetLib (base64url binary fields) plus the ceremony id.</summary>
public sealed record CeremonyOptionsResponseContracts(string FlowId, JsonNode? Options);
