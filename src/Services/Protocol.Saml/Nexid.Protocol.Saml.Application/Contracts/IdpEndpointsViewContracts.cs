namespace Nexid.Protocol.Saml.Application.Contracts;

/// <summary>What an administrator enters at the service provider: Nexid's IdP endpoints and signing certificates.</summary>
public sealed record IdpEndpointsViewContracts(string EntityId, string MetadataUrl, string SingleSignOnUrl, string SingleLogoutUrl, string SpEntityId, string AcsUrl,
    IReadOnlyList<CertificateViewContracts> SigningCertificates);
