using Nexid.Protocol.Saml.Domain;

namespace Nexid.Protocol.Saml.Application.Contracts;

public sealed record SamlLogoutRequestModelContracts(string Id, string Issuer, string Destination, SamlBindingType Binding, string NameId, string NameIdFormat,
    string SessionIndex, string? RelayState);
