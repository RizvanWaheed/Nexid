using Nexid.Audit.Domain;
using Nexid.Audit.Application.Services;
using Nexid.Auth;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Tests.Audit;

public sealed class WebhookTestsAudit
{
    [Fact]
    public void Signature_is_hmac_sha256_over_timestamp_and_body()
    {
        var sig = WebhookPayloadsServices.Sign("secret", "1700000000", "{}");
        Assert.Equal(64, sig.Length);
        Assert.Equal(sig, WebhookPayloadsServices.Sign("secret", "1700000000", "{}"));
        Assert.NotEqual(sig, WebhookPayloadsServices.Sign("secret", "1700000001", "{}"));
    }

    [Fact]
    public void Cef_escapes_header_and_extension()
    {
        var cef = WebhookPayloadsServices.ToCef(new AuditEvent
        {
            TenantId = Guid.NewGuid(), Sequence = 1, Timestamp = DateTimeOffset.UnixEpoch, Service = "session", EventType = "user|login",
            ActorDisplay = "a=b", PreviousHash = AuditChainServices.Genesis, Hash = "h",
        });
        Assert.StartsWith(@"CEF:0|Nexid|Identity Platform|1.0|user\|login|", cef);
        Assert.Contains(@"suser=a\=b", cef);
    }

    [Fact]
    public void Subscription_prefix_matching()
    {
        var s = new WebhookSubscription { Name = "x", Url = "https://x", SecretProtected = "x", EventPrefixes = ["user.login", "admin."] };
        Assert.True(s.Matches("user.login.failed"));
        Assert.True(s.Matches("admin.user.created"));
        Assert.False(s.Matches("user.registered"));
    }

    [Theory]
    [InlineData("https://siem.example.com/hook", true)]
    [InlineData("http://siem.example.com/hook", false)]
    [InlineData("https://10.1.2.3/hook", false)]
    [InlineData("https://192.168.0.5/hook", false)]
    [InlineData("https://audit/hook", false)]
    [InlineData("https://directory.internal/hook", false)]
    public void Ssrf_guard(string url, bool allowed)
    {
        var options = new NexidOptions();
        if (allowed) WebhookUrlPolicyServices.Validate(url, options);
        else Assert.Throws<DomainValidationExceptionDomain>(() => WebhookUrlPolicyServices.Validate(url, options));
    }
}
