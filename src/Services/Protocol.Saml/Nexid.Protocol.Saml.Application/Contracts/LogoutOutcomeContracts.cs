namespace Nexid.Protocol.Saml.Application.Contracts;

public sealed record LogoutOutcomeContracts(SamlOutboundContracts? Outbound, string? Error = null);
