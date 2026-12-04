using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Domain;
using Nexid.Protocol.Saml.Infrastructure.Adapters;

namespace Nexid.Tests.Saml;

/// <summary>End to end: Nexid's IdP role writes a Response, Nexid's SP role validates it.</summary>
public sealed class SamlCodecTestsSaml
{
    private const string Acs = "https://sp.example.com/acs";
    private const string SpEntity = "https://sp.example.com";
    private const string IdpEntity = "https://idp.example.com/saml/acme/metadata";
    private static readonly SamlCodecAdapters Codec = new(TimeProvider.System);

    private static SamlEnvelopeContracts Response(bool encrypt, bool signAssertion = true, bool signResponse = true, string? inResponseTo = "_req1", string audience = SpEntity)
    {
        var outbound = Codec.WriteResponse(new SamlResponseModelContracts(IdpEntity, Acs, inResponseTo, "rs", SamlStatusCodes.Success, null, null,
            new SamlAssertionModelContracts("alice@example.com", SamlUris.For(NameIdFormat.EmailAddress), audience, Acs, DateTimeOffset.UtcNow, "_idx", SamlAuthnContexts.MobileTwoFactor,
                [new SamlAttributeModelContracts("email", "urn:oasis:names:tc:SAML:2.0:attrname-format:basic", null, ["alice@example.com"]),
                 new SamlAttributeModelContracts("groups", "urn:oasis:names:tc:SAML:2.0:attrname-format:basic", null, ["admins", "staff"])],
                TimeSpan.FromMinutes(5)),
            signResponse, signAssertion, encrypt ? SamlTestKeysSaml.Sp.CertificatePem : null), SamlTestKeysSaml.Idp);
        Assert.True(outbound.IsPost);
        return new SamlEnvelopeContracts(SamlBindingType.Post, false, outbound.Fields["SAMLResponse"], outbound.Fields["RelayState"], null);
    }

    private static SamlResponseExpectationsContracts Expect(string? inResponseTo = "_req1", bool requireSignedAssertion = true) =>
        new(IdpEntity, [SamlTestKeysSaml.Idp.CertificatePem], SpEntity, Acs, inResponseTo, requireSignedAssertion, TimeSpan.FromMinutes(2), DateTimeOffset.UtcNow);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Response_is_accepted(bool encrypted)
    {
        var result = Codec.ReadResponse(Response(encrypted), Expect(), SamlTestKeysSaml.Sp);
        Assert.Equal("alice@example.com", result.NameId);
        Assert.Equal(new[] { "admins", "staff" }, result.Attributes["groups"]);
        Assert.Equal("_idx", result.SessionIndex);
        Assert.Contains(SamlAuthnContexts.MobileTwoFactor, result.AuthnContexts);
    }

    [Fact]
    public void Wrong_audience_is_rejected() =>
        Assert.Throws<SamlProtocolException>(() => Codec.ReadResponse(Response(false, audience: "https://other"), Expect(), SamlTestKeysSaml.Sp));

    [Fact]
    public void Response_to_another_request_is_rejected() =>
        Assert.Throws<SamlProtocolException>(() => Codec.ReadResponse(Response(false), Expect("_other"), SamlTestKeysSaml.Sp));

    [Fact]
    public void Unsigned_assertion_is_rejected_when_required() =>
        Assert.Throws<SamlProtocolException>(() => Codec.ReadResponse(Response(false, signAssertion: false), Expect(), SamlTestKeysSaml.Sp));

    [Fact]
    public void Signed_response_covers_unsigned_assertion_when_allowed()
    {
        var result = Codec.ReadResponse(Response(false, signAssertion: false), Expect(requireSignedAssertion: false), SamlTestKeysSaml.Sp);
        Assert.Equal("alice@example.com", result.NameId);
    }

    [Fact]
    public void Untrusted_idp_key_is_rejected()
    {
        var expectations = Expect() with { IdpCertificates = [SamlTestKeysSaml.Sp.CertificatePem] };
        Assert.Throws<SamlProtocolException>(() => Codec.ReadResponse(Response(false), expectations, SamlTestKeysSaml.Sp));
    }

    [Fact]
    public void Metadata_round_trip()
    {
        var xml = Codec.WriteMetadata(new SamlMetadataModelContracts(IdpEntity, true, "https://idp/sso", null, "https://idp/slo", [SamlTestKeysSaml.Idp.CertificatePem],
            [SamlUris.For(NameIdFormat.EmailAddress)], DateTimeOffset.UtcNow.AddDays(7)), SamlTestKeysSaml.Idp);
        var info = Codec.ReadMetadata(xml, identityProvider: true);
        Assert.Equal(IdpEntity, info.EntityId);
        Assert.Equal("https://idp/sso", info.SingleSignOnUrl);
        Assert.Equal(SamlBindingType.Redirect, info.SingleSignOnBinding);
        Assert.Single(info.SigningCertificates);
    }
}
