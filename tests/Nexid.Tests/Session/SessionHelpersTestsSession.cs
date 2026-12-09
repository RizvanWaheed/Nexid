using Nexid.Session.Application.Services;

namespace Nexid.Tests.Session;

/// <summary>Session tokens and the device labels of the session list.</summary>
public sealed class SessionHelpersTestsSession
{
    [Fact]
    public void Session_tokens_are_random_url_safe_and_stored_only_as_a_hash()
    {
        var a = SessionTokensServices.Generate();
        var b = SessionTokensServices.Generate();
        Assert.NotEqual(a, b);
        Assert.Equal(43, a.Length);
        Assert.DoesNotContain('+', a);
        Assert.DoesNotContain('/', a);
        Assert.DoesNotContain('=', a);

        var hash = SessionTokensServices.Hash(a);
        Assert.Equal(64, hash.Length);
        Assert.Equal(hash, SessionTokensServices.Hash(a));
        Assert.NotEqual(hash, SessionTokensServices.Hash(b));
    }

    [Theory]
    [InlineData("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0 Safari/537.36 Edg/140.0", "Edge on Windows")]
    [InlineData("Mozilla/5.0 (Macintosh; Intel Mac OS X 15_0) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Safari/605.1.15", "Safari on macOS")]
    [InlineData("Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) CriOS/140.0 Mobile/15E148 Safari/604.1", "Chrome on iPhone")]
    [InlineData("Mozilla/5.0 (X11; Linux x86_64; rv:140.0) Gecko/20100101 Firefox/140.0", "Firefox on Linux")]
    [InlineData("Mozilla/5.0 (Linux; Android 15) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0 Mobile Safari/537.36", "Chrome on Android")]
    [InlineData("curl/8.9", "Browser on Unknown OS")]
    [InlineData(null, "Unknown device")]
    [InlineData("  ", "Unknown device")]
    public void Devices_are_labelled_by_browser_and_system(string? userAgent, string expected) =>
        Assert.Equal(expected, UserAgentParserServices.Describe(userAgent));
}
