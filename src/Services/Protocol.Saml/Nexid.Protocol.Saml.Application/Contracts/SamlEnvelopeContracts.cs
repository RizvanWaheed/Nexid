using Nexid.Protocol.Saml.Domain;

namespace Nexid.Protocol.Saml.Application.Contracts;

/// <summary>An inbound SAML message as received. <see cref="RawQuery"/> is kept for HTTP-Redirect signature verification.</summary>
public sealed record SamlEnvelopeContracts(SamlBindingType Binding, bool IsRequest, string Message, string? RelayState, string? RawQuery);
