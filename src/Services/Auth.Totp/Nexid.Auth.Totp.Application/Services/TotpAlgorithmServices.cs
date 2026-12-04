using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Nexid.Auth.Totp.Application.Services;

/// <summary>RFC 6238 TOTP (HMAC-SHA1, 30-second step) compatible with every mainstream authenticator app.</summary>
public static class TotpAlgorithmServices
{
    public const int Period = 30;
    public const int Digits = 6;

    public static long TimeStep(DateTimeOffset time) => time.ToUnixTimeSeconds() / Period;

    public static string Compute(byte[] secret, long step, int digits = Digits)
    {
        Span<byte> counter = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counter, step);
        var hash = HMACSHA1.HashData(secret, counter);
        var offset = hash[^1] & 0x0F;
        var binary = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        var modulo = (int)Math.Pow(10, digits);
        return (binary % modulo).ToString(CultureInfo.InvariantCulture).PadLeft(digits, '0');
    }

    /// <summary>Accepts ±1 step of clock drift, never a step at or below <paramref name="lastUsedStep"/>.</summary>
    /// <returns>The matched time step, or null.</returns>
    public static long? Verify(byte[] secret, string code, DateTimeOffset now, long lastUsedStep, int window = 1)
    {
        if (code.Length != Digits || !code.All(char.IsAsciiDigit)) return null;
        var current = TimeStep(now);
        for (var delta = -window; delta <= window; delta++)
        {
            var step = current + delta;
            if (step <= lastUsedStep) continue;
            if (CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Compute(secret, step)), Encoding.ASCII.GetBytes(code)))
                return step;
        }
        return null;
    }
}
