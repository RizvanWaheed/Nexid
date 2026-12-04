using System.Security.Claims;
using Nexid.Auth;
using Nexid.Auth.Security;
using Nexid.Tests.Support;

namespace Nexid.Tests.Security;

public sealed class InternalTokenServiceTestsSecurity
{
    [Fact]
    public async Task Round_trips_with_issuer_use_and_audience()
    {
        var gateway = TokensSupport.For(ServiceNames.Gateway);
        var session = TokensSupport.For(ServiceNames.Session);
        var token = gateway.Issue([new Claim(NexidClaimsSecurity.Subject, "u1")], TokenUsesSecurity.User, TimeSpan.FromMinutes(2), audience: "aud");

        var principal = await session.ValidateAsync(token, TokenUsesSecurity.User, "aud");
        Assert.Equal("u1", principal?.FindFirst(NexidClaimsSecurity.Subject)?.Value);
        Assert.Equal(InternalTokenServiceSecurity.IssuerFor(ServiceNames.Gateway), gateway.Issuer);
    }

    [Fact]
    public async Task Rejects_wrong_use_audience_or_issuer()
    {
        var password = TokensSupport.For(ServiceNames.Password);
        var token = password.Issue([new Claim(NexidClaimsSecurity.Subject, "u1")], TokenUsesSecurity.Factor, TimeSpan.FromMinutes(2), audience: AssertionIssuerSecurity.Audience);

        Assert.Null(await password.ValidateAsync(token, TokenUsesSecurity.User, AssertionIssuerSecurity.Audience));
        Assert.Null(await password.ValidateAsync(token, TokenUsesSecurity.Factor, "other"));
        Assert.Null(await password.ValidateAsync(token, TokenUsesSecurity.Factor, AssertionIssuerSecurity.Audience, [InternalTokenServiceSecurity.IssuerFor(ServiceNames.Totp)]));
        Assert.NotNull(await password.ValidateAsync(token, TokenUsesSecurity.Factor, AssertionIssuerSecurity.Audience));
    }

    [Fact]
    public async Task Rejects_tampered_tokens()
    {
        var gateway = TokensSupport.For(ServiceNames.Gateway);
        var token = gateway.Issue([new Claim(NexidClaimsSecurity.Subject, "u1")], TokenUsesSecurity.User, TimeSpan.FromMinutes(2));
        var tampered = token[..^4] + (token[^4] == 'A' ? "BBBB" : "AAAA");
        Assert.Null(await gateway.ValidateAsync(tampered, TokenUsesSecurity.User));
    }

    [Fact]
    public void Production_requires_a_configured_key() =>
        Assert.Throws<InvalidOperationException>(() => new InternalTokenServiceSecurity(
            Microsoft.Extensions.Options.Options.Create(new InternalTokenOptionsSecurity { Service = "x" }), new TestHostEnvironmentSupport("Production"), TimeProvider.System,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<InternalTokenServiceSecurity>.Instance));
}
