using Nexid.Protocol.Saml.Domain;

namespace Nexid.Protocol.Saml.Application.Contracts;

public sealed record SamlAuthnRequestModelContracts(string Id, string Issuer, string Destination, SamlBindingType Binding, string AcsUrl, string? NameIdFormat,
    bool Sign, string? RelayState);
