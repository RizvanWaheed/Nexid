using System.Security.Cryptography.Xml;
using System.Xml;
using Nexid.Protocol.WsFederation.Application.Contracts;
using Nexid.Protocol.WsFederation.Domain;
using Nexid.Protocol.WsFederation.Infrastructure.Adapters;
using Nexid.Protocols.Saml.Core;
using Nexid.Auth.SharedKernel;

namespace Nexid.Tests.WsFederation;

public sealed class WsFederationTestsWsFederation
{
    private static readonly WsFedTokenWriterAdapters Writer = new(TimeProvider.System);
    private static readonly Lazy<WsFedKeyMaterialContracts> Key = new(() =>
    {
        var (cert, key, _) = Writer.CreateSigningCertificate("WS-Fed test");
        return new WsFedKeyMaterialContracts(cert, key);
    });

    private sealed class AssertionIdResolver(XmlElement e) : SignedXml(e)
    {
        public override XmlElement? GetIdElement(XmlDocument? document, string idValue) =>
            document?.SelectSingleNode($"//*[@AssertionID='{idValue}' or @ID='{idValue}']") as XmlElement;
    }

    [Theory]
    [InlineData(WsFedTokenType.Saml11, "urn:oasis:names:tc:SAML:1.0:assertion")]
    [InlineData(WsFedTokenType.Saml20, "urn:oasis:names:tc:SAML:2.0:assertion")]
    public void Sign_in_response_carries_a_verifiable_signed_token(WsFedTokenType type, string ns)
    {
        var rstr = Writer.WriteSignInResponse(new WsFedTokenModelContracts("https://idp/wsfed/acme", "urn:sharepoint:portal", type, "alice@example.com", null,
            DateTimeOffset.UtcNow, WsFedAuthMethods.Saml11(["pwd"]),
            [new WsFedClaimContracts(ClaimTypeUrisDomain.For("email")!.Microsoft, ["alice@example.com"]), new WsFedClaimContracts("department", ["IT"])], TimeSpan.FromHours(1)), Key.Value);

        var doc = SamlXml.Load(rstr);
        var assertion = (XmlElement)doc.GetElementsByTagName("Assertion", ns)[0]!;
        var signed = new AssertionIdResolver(assertion);
        signed.LoadXml((XmlElement)assertion.GetElementsByTagName("Signature", SamlNs.DSig)[0]!);
        Assert.True(signed.CheckSignature(SamlCertificates.Public(Key.Value.CertificatePem), true));
        Assert.Contains("urn:sharepoint:portal", rstr);
    }

    [Fact]
    public void Reply_must_be_registered()
    {
        var rp = new WsFedRelyingParty { Realm = "urn:app", ReplyUrls = ["https://app/signin", "https://app/alt"] };
        Assert.Equal("https://app/signin", rp.ResolveReply(null));
        Assert.Equal("https://app/alt", rp.ResolveReply("https://app/alt"));
        Assert.Null(rp.ResolveReply("https://evil/signin"));
    }
}
