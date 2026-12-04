namespace Nexid.Protocol.Saml.Application.Contracts;

public sealed record IdentityProviderViewContracts(Guid Id, IdentityProviderInputContracts Settings, IReadOnlyList<CertificateViewContracts> Certificates, string SpEntityId, string AcsUrl,
    string SpMetadataUrl, DateTimeOffset CreatedAt);
