using Nexid.AppRegistry.Domain;
using Nexid.Protocol.OAuth.Domain;
using Nexid.Protocol.Oidc.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Tests.OAuth;

public sealed class OAuthOidcRulesTestsOAuth
{
    [Theory]
    [InlineData(ApplicationKindDomain.Web, "https://app.example.com/cb", true)]
    [InlineData(ApplicationKindDomain.Web, "http://app.example.com/cb", false)]
    [InlineData(ApplicationKindDomain.SinglePage, "http://localhost:4200/cb", true)]
    [InlineData(ApplicationKindDomain.Native, "com.example.app:/oauth", true)]
    [InlineData(ApplicationKindDomain.Web, "com.example.app:/oauth", false)]
    [InlineData(ApplicationKindDomain.Web, "https://app.example.com/cb#frag", false)]
    public void Redirect_uri_policy(ApplicationKindDomain kind, string uri, bool valid)
    {
        var ex = Record.Exception(() => RedirectUriPolicy.Validate(kind, [uri], []));
        Assert.Equal(valid, ex is null);
    }

    [Fact]
    public void Machine_clients_have_no_redirects() =>
        Assert.Throws<DomainValidationExceptionDomain>(() => RedirectUriPolicy.Validate(ApplicationKindDomain.Machine, ["https://x/cb"], []));

    [Fact]
    public void Max_age_forces_reauthentication()
    {
        var now = DateTimeOffset.UtcNow;
        Assert.True(AuthenticationFreshness.IsExceeded(now.AddMinutes(-10), 60, now));
        Assert.False(AuthenticationFreshness.IsExceeded(now.AddSeconds(-30), 60, now));
        Assert.False(AuthenticationFreshness.IsExceeded(now.AddDays(-1), null, now));
        Assert.True(AuthenticationFreshness.IsExceeded(null, 0, now));
    }

    [Fact]
    public void Acr_values_request_mfa() => Assert.True(AcrPolicy.RequestMfa("silver urn:nexid:mfa"));

    [Fact]
    public void Only_minted_client_ids_are_globally_unique()
    {
        Assert.True(ProtocolKeyScope.IsGlobal(AppProtocolDomain.Oidc));
        Assert.True(ProtocolKeyScope.IsGlobal(AppProtocolDomain.OAuth));
        Assert.False(ProtocolKeyScope.IsGlobal(AppProtocolDomain.Saml));
        Assert.False(ProtocolKeyScope.IsGlobal(AppProtocolDomain.WsFederation));
    }
}
