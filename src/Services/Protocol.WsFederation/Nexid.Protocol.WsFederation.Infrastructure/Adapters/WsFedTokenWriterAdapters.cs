using Nexid.Protocol.WsFederation.Application.Abstractions;
using Nexid.Protocol.WsFederation.Application.Contracts;
using Nexid.Protocol.WsFederation.Domain;
using Nexid.Protocols.Saml.Core;
using Nexid.Auth.SharedKernel;

namespace Nexid.Protocol.WsFederation.Infrastructure.Adapters;

public sealed class WsFedTokenWriterAdapters(TimeProvider time) : IWsFedTokenWriterAbstractions
{
    private static readonly IReadOnlyList<string> OfferedClaims = new[] { "sub", "email", "name", "given_name", "family_name", "preferred_username", "role", "groups" }
        .Select(c => ClaimTypeUrisDomain.For(c)!.Microsoft).ToList();

    public string WriteSignInResponse(WsFedTokenModelContracts m, WsFedKeyMaterialContracts key)
    {
        using var cert = SamlCertificates.WithKey(key.CertificatePem, key.PrivateKeyPem);
        var now = time.GetUtcNow();
        var notBefore = now.AddMinutes(-1);
        var expires = now + m.Lifetime;
        if (m.TokenType == WsFedTokenType.Saml11)
            return WsFederationWriter.Saml11Response(m.Realm, new Saml11AssertionSpec(SamlXml.NewId(), m.Issuer, now, notBefore, expires, m.Realm, m.NameId,
                m.NameIdFormat, m.AuthnMethod, m.AuthnInstant, m.Claims.Select(c => new Saml11AttributeSpec(c.Type, c.Values)).ToList()), cert);

        return WsFederationWriter.Saml20Response(m.Realm, new Saml2AssertionSpec(SamlXml.NewId(), m.Issuer, now, m.NameId,
            m.NameIdFormat ?? "urn:oasis:names:tc:SAML:1.1:nameid-format:unspecified", null, null, null, notBefore, expires, m.Realm, m.AuthnInstant, null,
            m.AuthnMethod, m.Claims.Select(c => new Saml2AttributeSpec(c.Type, SamlNs.AttrNameFormatUri, null, c.Values)).ToList()), cert);
    }

    public string WriteMetadata(string entityId, string passiveEndpoint, IReadOnlyList<string> certificates, WsFedKeyMaterialContracts key)
    {
        using var cert = SamlCertificates.WithKey(key.CertificatePem, key.PrivateKeyPem);
        return WsFederationWriter.Metadata(entityId, passiveEndpoint, certificates.Select(SamlCertificates.Base64Body).ToList(), OfferedClaims, cert,
            time.GetUtcNow().AddDays(7));
    }

    public (string CertificatePem, string PrivateKeyPem, DateTimeOffset NotAfter) CreateSigningCertificate(string subject) =>
        SamlCertificates.CreateSelfSigned(subject, 3, time.GetUtcNow());

    public string Thumbprint(string certificatePem) => SamlCertificates.Thumbprint(certificatePem);
}
