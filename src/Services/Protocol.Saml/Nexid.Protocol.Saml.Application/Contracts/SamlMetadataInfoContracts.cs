using Nexid.Protocol.Saml.Domain;

namespace Nexid.Protocol.Saml.Application.Contracts;

/// <summary>Imported partner metadata.</summary>
public sealed record SamlMetadataInfoContracts(string EntityId, IReadOnlyList<AcsEndpoint> AssertionConsumerServices, string? SingleSignOnUrl, SamlBindingType SingleSignOnBinding,
    string? SingleLogoutUrl, SamlBindingType SingleLogoutBinding, IReadOnlyList<string> SigningCertificates, string? EncryptionCertificate,
    IReadOnlyList<string> NameIdFormats, bool SignsRequests, bool WantsAssertionsSigned);
