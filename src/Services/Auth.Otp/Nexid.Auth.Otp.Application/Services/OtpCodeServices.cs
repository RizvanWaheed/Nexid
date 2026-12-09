using System.Buffers.Text;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Nexid.Auth.Otp.Application.Services;

/// <summary>Random codes and tokens, their hashes, and masked destinations for display.</summary>
public static class OtpCodeServices
{
    /// <summary>A uniformly random numeric code of <paramref name="length"/> digits (leading zeros kept).</summary>
    public static string NewCode(int length)
    {
        length = Math.Clamp(length, 6, 10);
        var sb = new StringBuilder(length);
        for (var i = 0; i < length; i++) sb.Append((char)('0' + RandomNumberGenerator.GetInt32(10)));
        return sb.ToString();
    }

    /// <summary>256-bit random, URL-safe token (magic links, browser bindings, activation codes).</summary>
    public static string NewToken() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    /// <summary>A short activation code that is easy to type: 10 characters from an unambiguous alphabet.</summary>
    public static string NewActivationCode()
    {
        const string alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
        var chars = new char[10];
        for (var i = 0; i < chars.Length; i++) chars[i] = alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
        return new string(chars);
    }

    /// <summary>Hash of a code, bound to its challenge (the same code in two challenges hashes differently).</summary>
    public static string HashCode(Guid challengeId, string code) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(challengeId.ToString("N") + ":" + Normalize(code))));

    public static string HashToken(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token.Trim())));

    /// <summary>Constant-time comparison of two hex hashes.</summary>
    public static bool Same(string? a, string? b) =>
        a is not null && b is not null && a.Length == b.Length
        && CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(a), Encoding.ASCII.GetBytes(b));

    /// <summary>Digits only: "123 456" and "123-456" are the same code.</summary>
    public static string Normalize(string? code) => new((code ?? string.Empty).Where(char.IsAsciiDigit).ToArray());

    /// <summary><c>alice@example.com</c> → <c>a•••e@example.com</c>.</summary>
    public static string MaskEmail(string email)
    {
        var at = email.LastIndexOf('@');
        if (at <= 0) return "•••";
        var local = email[..at];
        var shown = local.Length <= 2 ? local[..1] + "•••" : local[0] + "•••" + local[^1];
        return shown + email[at..];
    }

    /// <summary><c>+923001234567</c> → <c>+92••••••4567</c> (first two digits and last four).</summary>
    public static string MaskPhone(string e164) =>
        e164.Length < 9 ? "•••" : e164[..3] + new string('•', e164.Length - 7) + e164[^4..];

    public static int Seconds(TimeSpan span) => (int)Math.Ceiling(Math.Max(0, span.TotalSeconds));

    public static string Format(int value) => value.ToString(CultureInfo.InvariantCulture);
}
