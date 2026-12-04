using Nexid.Protocol.Saml.Application.Contracts;

namespace Nexid.Protocol.Saml.Application.Abstractions;

/// <summary>SAML 2.0 XML encoding, signatures and encryption (Infrastructure adapter over Nexid.Protocols.Saml.Core).</summary>
public interface ISamlCodecAbstractions
{
    SamlAuthnRequestContracts ReadAuthnRequest(SamlEnvelopeContracts envelope);
    SamlLogoutMessageContracts ReadLogoutMessage(SamlEnvelopeContracts envelope);
    /// <summary>Query signature (Redirect) or root enveloped signature (POST).</summary>
    bool VerifySignature(SamlEnvelopeContracts envelope, IReadOnlyList<string> certificates);
    SamlOutboundContracts WriteResponse(SamlResponseModelContracts model, SamlKeyMaterialContracts key);
    SamlOutboundContracts WriteLogoutRequest(SamlLogoutRequestModelContracts model, SamlKeyMaterialContracts key);
    SamlOutboundContracts WriteLogoutResponse(SamlLogoutResponseModelContracts model, SamlKeyMaterialContracts key);
    SamlOutboundContracts WriteAuthnRequest(SamlAuthnRequestModelContracts model, SamlKeyMaterialContracts key);
    /// <summary>Validates a Response at the SP's ACS (signatures, XSW, conditions, audience, recipient). Throws <c>SamlProtocolException</c>.</summary>
    SamlAssertionResultContracts ReadResponse(SamlEnvelopeContracts envelope, SamlResponseExpectationsContracts expectations, SamlKeyMaterialContracts decryptionKey);
    string WriteMetadata(SamlMetadataModelContracts model, SamlKeyMaterialContracts key);
    SamlMetadataInfoContracts ReadMetadata(string xml, bool identityProvider);
}
