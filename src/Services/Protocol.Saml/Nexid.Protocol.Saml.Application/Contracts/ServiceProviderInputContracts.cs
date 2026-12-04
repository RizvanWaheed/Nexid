using Nexid.Protocol.Saml.Domain;

namespace Nexid.Protocol.Saml.Application.Contracts;

public sealed record ServiceProviderInputContracts(
    string EntityId,
    List<AcsEndpoint> AssertionConsumerServices,
    string? SingleLogoutUrl,
    SamlBindingType SingleLogoutBinding,
    List<string> SigningCertificates,
    string? EncryptionCertificate,
    bool RequireSignedRequests,
    bool SignResponse,
    bool SignAssertion,
    bool EncryptAssertion,
    NameIdFormat NameIdFormat,
    string? NameIdClaim,
    AttributeProfile AttributeProfile,
    int AssertionLifetimeMinutes,
    bool AllowIdpInitiated,
    string? DefaultRelayState);
