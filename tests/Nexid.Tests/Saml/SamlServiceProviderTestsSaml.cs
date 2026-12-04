using Nexid.Protocol.Saml.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Tests.Saml;

public sealed class SamlServiceProviderTestsSaml
{
    private static SamlServiceProvider Sp() => new()
    {
        EntityId = "https://sp",
        RequireSignedRequests = false,
        AssertionConsumerServices =
        [
            new AcsEndpoint("https://sp/acs", 0, false, SamlBindingType.Post),
            new AcsEndpoint("https://sp/acs2", 1, true, SamlBindingType.Post),
            new AcsEndpoint("https://sp/redirect", 2, false, SamlBindingType.Redirect),
        ],
    };

    [Fact]
    public void Default_and_indexed_and_url_selection()
    {
        Assert.Equal("https://sp/acs2", Sp().ResolveAcs(null, null).Url);
        Assert.Equal("https://sp/acs", Sp().ResolveAcs(null, 0).Url);
        Assert.Equal("https://sp/acs", Sp().ResolveAcs("https://sp/acs", null).Url);
    }

    [Fact]
    public void Unregistered_urls_and_non_post_bindings_are_refused()
    {
        Assert.Throws<SamlProtocolException>(() => Sp().ResolveAcs("https://evil/acs", null));
        Assert.Throws<SamlProtocolException>(() => Sp().ResolveAcs(null, 2));
    }

    [Fact]
    public void Validation_requires_https_and_signing_keys_when_requests_must_be_signed()
    {
        var sp = Sp();
        sp.AssertionConsumerServices.Add(new AcsEndpoint("http://sp.example.com/acs", 9, false, SamlBindingType.Post));
        Assert.Throws<DomainValidationExceptionDomain>(sp.Validate);
        var signed = Sp();
        signed.RequireSignedRequests = true;
        Assert.Throws<DomainValidationExceptionDomain>(signed.Validate);
    }

    [Theory]
    [InlineData(new[] { "pwd" }, SamlAuthnContexts.PasswordProtectedTransport)]
    [InlineData(new[] { "pwd", "otp", "mfa" }, SamlAuthnContexts.MobileTwoFactor)]
    [InlineData(new[] { "kerberos" }, SamlAuthnContexts.Kerberos)]
    public void Authn_context_reflects_amr(string[] amr, string expected) => Assert.Equal(expected, SamlAuthnContexts.For(amr, []));

    [Fact]
    public void Mfa_context_requests_are_detected() =>
        Assert.True(SamlAuthnContexts.RequestsMfa(["http://schemas.microsoft.com/claims/multipleauthn"]));
}
