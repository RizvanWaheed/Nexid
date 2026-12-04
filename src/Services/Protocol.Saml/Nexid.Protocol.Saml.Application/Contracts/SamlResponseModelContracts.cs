namespace Nexid.Protocol.Saml.Application.Contracts;

public sealed record SamlResponseModelContracts(string Issuer, string Destination, string? InResponseTo, string? RelayState, string Status, string? SubStatus,
    string? StatusMessage, SamlAssertionModelContracts? Assertion, bool SignResponse, bool SignAssertion, string? EncryptionCertificate);
