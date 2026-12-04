using System.Text;
using Nexid.Auth.Totp.Application.Services;

namespace Nexid.Tests.Totp;

/// <summary>RFC 6238 Appendix B test vectors (HMAC-SHA1, 8 digits, 30-second steps).</summary>
public sealed class TotpAlgorithmTestsTotp
{
    private static readonly byte[] Secret = Encoding.ASCII.GetBytes("12345678901234567890");

    [Theory]
    [InlineData(59L, "94287082")]
    [InlineData(1111111109L, "07081804")]
    [InlineData(1111111111L, "14050471")]
    [InlineData(1234567890L, "89005924")]
    [InlineData(2000000000L, "69279037")]
    [InlineData(20000000000L, "65353130")]
    public void Matches_rfc6238_vectors(long unixTime, string expected) =>
        Assert.Equal(expected, TotpAlgorithmServices.Compute(Secret, unixTime / TotpAlgorithmServices.Period, 8));

    [Fact]
    public void Accepts_adjacent_step_and_rejects_replay()
    {
        var now = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);
        var step = TotpAlgorithmServices.TimeStep(now);
        var code = TotpAlgorithmServices.Compute(Secret, step - 1);

        Assert.Equal(step - 1, TotpAlgorithmServices.Verify(Secret, code, now, lastUsedStep: 0));
        Assert.Null(TotpAlgorithmServices.Verify(Secret, code, now, lastUsedStep: step - 1));
        Assert.Null(TotpAlgorithmServices.Verify(Secret, "12ab56", now, 0));
    }

    [Fact]
    public void Base32_round_trips()
    {
        var bytes = Enumerable.Range(0, 20).Select(i => (byte)(i * 13)).ToArray();
        Assert.Equal(bytes, Base32Services.Decode(Base32Services.Encode(bytes)));
    }
}
