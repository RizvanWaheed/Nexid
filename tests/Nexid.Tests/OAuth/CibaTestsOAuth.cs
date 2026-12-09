using Nexid.Auth.Email;
using Nexid.Protocol.OAuth.Application.Services;
using Nexid.Protocol.OAuth.Domain;

namespace Nexid.Tests.OAuth;

/// <summary>OpenID Connect CIBA: binding messages, user codes, expiry, polling, notification endpoints, approval e-mail.</summary>
public sealed class CibaTestsOAuth
{
    [Theory]
    [InlineData(null, true)]
    [InlineData("Order #A-1043", true)]
    [InlineData("Paiement 42 €", true)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("<b>click</b>", false)]
    [InlineData("line\nbreak", false)]
    [InlineData("rtl‮txt", false)]   // bidi override could disguise the message
    public void Binding_messages_are_short_plain_text(string? message, bool valid) => Assert.Equal(valid, CibaRules.IsValidBindingMessage(message));

    [Fact]
    public void Binding_messages_are_at_most_64_characters()
    {
        Assert.True(CibaRules.IsValidBindingMessage(new string('a', 64)));
        Assert.False(CibaRules.IsValidBindingMessage(new string('a', 65)));
    }

    [Theory]
    [InlineData(null, 300, 300)]
    [InlineData(120, 300, 120)]
    [InlineData(5, 300, 30)]          // at least 30 seconds
    [InlineData(3600, 300, 600)]      // at most the installation's maximum
    [InlineData(0, 900, 600)]
    public void Expiry_is_requested_then_default_within_limits(int? requested, int defaults, int expected) =>
        Assert.Equal(TimeSpan.FromSeconds(expected), CibaRules.Expiry(requested, defaults, TimeSpan.FromMinutes(10)));

    [Fact]
    public void Polling_too_fast_slows_the_client_down()
    {
        var now = DateTimeOffset.UtcNow;
        Assert.Equal(("authorization_pending", 5), CibaRules.Pending(null, 5, now));
        Assert.Equal(("authorization_pending", 5), CibaRules.Pending(now.AddSeconds(-6), 5, now));
        Assert.Equal(("slow_down", 10), CibaRules.Pending(now.AddSeconds(-2), 5, now));
        Assert.Equal(("slow_down", 60), CibaRules.Pending(now.AddSeconds(-1), 58, now));
    }

    [Theory]
    [InlineData("https://agent.example.com/ciba", false, true)]
    [InlineData("http://agent.example.com/ciba", false, false)]
    [InlineData("http://127.0.0.1:9000/ciba", false, false)]
    [InlineData("http://127.0.0.1:9000/ciba", true, true)]
    [InlineData("https://user:pw@agent.example.com/ciba", false, false)]
    [InlineData("https://agent.example.com/ciba#x", false, false)]
    [InlineData(null, false, false)]
    public void Ping_endpoints_are_https(string? uri, bool loopback, bool valid) => Assert.Equal(valid, CibaRules.IsValidNotificationEndpoint(uri, loopback));

    [Fact]
    public void User_codes_are_hashed_with_a_salt_and_checked_in_constant_time()
    {
        var a = CibaService.HashCode("4711-blue");
        var b = CibaService.HashCode("4711-blue");
        Assert.NotEqual(a, b);
        Assert.DoesNotContain("4711", a);
        Assert.True(CibaService.VerifyCode("4711-blue", a));
        Assert.False(CibaService.VerifyCode("4711-Blue", a));
        Assert.False(CibaService.VerifyCode("4711-blue", "plain"));
        Assert.True(CibaRules.IsValidUserCode("4711"));
        Assert.False(CibaRules.IsValidUserCode("471"));
        Assert.False(CibaRules.IsValidUserCode(" 4711"));
    }

    [Fact]
    public void Request_ids_are_stored_hashed() => Assert.Equal(64, CibaService.Hash("nxc_x").Length);

    [Fact]
    public void Defaults_are_off_and_ask_for_a_binding_message()
    {
        var policy = new CibaPolicy();
        Assert.False(policy.Enabled);
        Assert.True(policy.RequireBindingMessage);
        Assert.False(policy.Sms);
        Assert.False(new OAuthClient { ClientId = "x", OpenIddictApplicationId = "y" }.Ciba);
    }

    [Theory]
    [InlineData("en")]
    [InlineData("de")]
    [InlineData("ja")]
    public void Approval_email_shows_the_client_and_the_binding_message_encoded(string locale)
    {
        var (subject, html) = EmailTemplatesEmail.Approval("Nexid", "Contoso", "Agent <x>", "Order #1 & co", "https://id.example/account/agent-approvals", locale);
        Assert.Contains("Agent <x>", subject);
        Assert.Contains("Agent &lt;x&gt;", html);
        Assert.Contains("Order #1 &amp; co", html);
        Assert.Contains("https://id.example/account/agent-approvals", html);
        Assert.Contains("https://id.example", EmailTemplatesEmail.SmsApproval("Contoso", "Agent", "https://id.example/a", locale));
    }
}
