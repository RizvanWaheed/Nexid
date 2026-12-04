using System.Xml;
using Nexid.Protocols.Saml.Core;

namespace Nexid.Tests.Saml;

public sealed class SamlSignatureTestsSaml
{
    private static (XmlDocument Doc, XmlElement Assertion) SignedAssertion()
    {
        var doc = SamlXml.NewDocument();
        var response = Saml2Writer.ProtocolMessage(doc, "Response", SamlXml.NewId(), "https://idp", DateTimeOffset.UtcNow, "https://sp/acs", null);
        Saml2Writer.Status(response, SamlNs.StatusSuccess, null, null);
        var now = DateTimeOffset.UtcNow;
        var assertion = Saml2Writer.Assertion(response, new Saml2AssertionSpec(SamlXml.NewId(), "https://idp", now, "alice@example.com",
            "urn:oasis:names:tc:SAML:1.1:nameid-format:emailAddress", null, "https://sp/acs", null, now.AddMinutes(-1), now.AddMinutes(5), "https://sp", now, "_s1",
            "urn:oasis:names:tc:SAML:2.0:ac:classes:PasswordProtectedTransport", [new Saml2AttributeSpec("email", SamlNs.AttrNameFormatBasic, null, ["alice@example.com"])]));
        using var cert = SamlCertificates.WithKey(SamlTestKeysSaml.Idp.CertificatePem, SamlTestKeysSaml.Idp.PrivateKeyPem);
        SamlSignature.Sign(assertion, cert);
        // Round-trip through text, as a relying party receives it.
        var parsed = SamlXml.Load(doc.OuterXml);
        return (parsed, (XmlElement)parsed.GetElementsByTagName("Assertion", SamlNs.Assertion)[0]!);
    }

    private static IReadOnlyList<System.Security.Cryptography.X509Certificates.X509Certificate2> Trusted() => [SamlCertificates.Public(SamlTestKeysSaml.Idp.CertificatePem)];

    [Fact]
    public void Valid_signature_verifies_and_signature_follows_issuer()
    {
        var (_, assertion) = SignedAssertion();
        Assert.True(SamlSignature.Verify(assertion, Trusted()));
        var children = assertion.ChildNodes.OfType<XmlElement>().Select(e => e.LocalName).ToList();
        Assert.Equal(new[] { "Issuer", "Signature", "Subject" }, children.Take(3));
    }

    [Fact]
    public void Tampering_breaks_the_signature()
    {
        var (_, assertion) = SignedAssertion();
        assertion.GetElementsByTagName("NameID", SamlNs.Assertion)[0]!.InnerText = "mallory@example.com";
        Assert.False(SamlSignature.Verify(assertion, Trusted()));
    }

    [Fact]
    public void Untrusted_key_is_rejected()
    {
        var (_, assertion) = SignedAssertion();
        Assert.False(SamlSignature.Verify(assertion, [SamlCertificates.Public(SamlTestKeysSaml.Sp.CertificatePem)]));
    }

    [Fact]
    public void Signature_wrapping_with_a_copied_signature_is_rejected()
    {
        // XSW: an attacker copies the signed assertion's signature onto a forged assertion carrying the same ID.
        var (doc, original) = SignedAssertion();
        var forged = (XmlElement)original.CloneNode(true);
        forged.GetElementsByTagName("NameID", SamlNs.Assertion)[0]!.InnerText = "admin@example.com";
        original.ParentNode!.AppendChild(forged);
        Assert.False(SamlSignature.Verify(forged, Trusted()));   // duplicate IDs
        Assert.False(SamlSignature.Verify(original, Trusted()));
        _ = doc;
    }

    [Fact]
    public void Unsigned_element_does_not_verify()
    {
        var (_, assertion) = SignedAssertion();
        assertion.RemoveChild(assertion.GetElementsByTagName("Signature", SamlNs.DSig)[0]!);
        Assert.False(SamlSignature.HasSignature(assertion));
        Assert.False(SamlSignature.Verify(assertion, Trusted()));
    }

    [Fact]
    public void Dtd_is_refused()
    {
        Assert.Throws<SamlFormatException>(() =>
            SamlXml.Load("<?xml version=\"1.0\"?><!DOCTYPE x [<!ENTITY e SYSTEM \"file:///etc/passwd\">]><x>&e;</x>"));
    }

    [Fact]
    public void Redirect_binding_signature_round_trips_and_detects_tampering()
    {
        using var cert = SamlCertificates.WithKey(SamlTestKeysSaml.Sp.CertificatePem, SamlTestKeysSaml.Sp.PrivateKeyPem);
        var url = SamlBindings.RedirectUrl("https://idp/sso", "SAMLRequest", "<samlp:AuthnRequest xmlns:samlp=\"urn:oasis:names:tc:SAML:2.0:protocol\"/>", "state 1",
            cert);
        var query = new Uri(url).Query;
        var trusted = new[] { SamlCertificates.Public(SamlTestKeysSaml.Sp.CertificatePem) };
        Assert.True(SamlBindings.VerifyRedirect(query, trusted));
        Assert.False(SamlBindings.VerifyRedirect(query.Replace("RelayState=state%201", "RelayState=state%202"), trusted));
        Assert.False(SamlBindings.VerifyRedirect(query + "&RelayState=dup", trusted));
    }

    [Fact]
    public void Deflate_round_trip()
    {
        const string xml = "<a>hello</a>";
        Assert.Equal(xml, SamlBindings.Inflate(SamlBindings.Deflate(xml)));
    }
}
