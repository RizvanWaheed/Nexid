namespace Nexid.Auth.Otp.Application.Services;

/// <summary>Phone numbers in E.164 (<c>+</c>, country code, subscriber number; 8–15 digits) and the SMS country allow-list.</summary>
public static class PhoneNumberServices
{
    /// <summary>Normalises "+92 (300) 123-4567" or "0092 300 1234567" to "+923001234567"; null when not an international number.</summary>
    public static string? Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        var s = input.Trim();
        if (s.StartsWith("00", StringComparison.Ordinal)) s = "+" + s[2..];
        if (!s.StartsWith('+')) return null;
        var digits = new string(s[1..].Where(char.IsAsciiDigit).ToArray());
        if (s[1..].Any(c => !char.IsAsciiDigit(c) && c is not (' ' or '-' or '(' or ')' or '.'))) return null;
        return digits.Length is >= 8 and <= 15 && digits[0] != '0' ? "+" + digits : null;
    }

    /// <summary>True when the list is empty or the number starts with one of the calling codes (<c>+92</c>, <c>+1</c>…).</summary>
    public static bool Allowed(IReadOnlyCollection<string> callingCodes, string e164)
    {
        var codes = callingCodes.Select(c => "+" + new string(c.Where(char.IsAsciiDigit).ToArray())).Where(c => c.Length > 1).ToList();
        return codes.Count == 0 || codes.Any(c => e164.StartsWith(c, StringComparison.Ordinal));
    }
}
