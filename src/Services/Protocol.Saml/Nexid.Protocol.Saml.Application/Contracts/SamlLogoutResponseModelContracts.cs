using Nexid.Protocol.Saml.Domain;

namespace Nexid.Protocol.Saml.Application.Contracts;

public sealed record SamlLogoutResponseModelContracts(string Issuer, string Destination, SamlBindingType Binding, string InResponseTo, string Status, string? RelayState);
