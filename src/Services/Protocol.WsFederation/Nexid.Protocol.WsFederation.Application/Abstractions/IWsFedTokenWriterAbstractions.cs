using Nexid.Protocol.WsFederation.Application.Contracts;

namespace Nexid.Protocol.WsFederation.Application.Abstractions;

/// <summary>Token and metadata XML (Infrastructure adapter over Nexid.Protocols.Saml.Core).</summary>
public interface IWsFedTokenWriterAbstractions
{
    /// <summary>The wresult value: a RequestSecurityTokenResponse with a signed assertion.</summary>
    string WriteSignInResponse(WsFedTokenModelContracts model, WsFedKeyMaterialContracts key);
    string WriteMetadata(string entityId, string passiveEndpoint, IReadOnlyList<string> certificates, WsFedKeyMaterialContracts key);
    (string CertificatePem, string PrivateKeyPem, DateTimeOffset NotAfter) CreateSigningCertificate(string subject);
    string Thumbprint(string certificatePem);
}
