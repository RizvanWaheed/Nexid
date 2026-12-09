using System.Globalization;
using System.Text.RegularExpressions;

namespace Nexid.Tenant.Application.Services;

/// <summary>Domain names for home-realm discovery: lower-case ASCII (IDN to punycode), at least two labels, no wildcards.</summary>
public static partial class DomainNameServices
{
    private static readonly IdnMapping Idn = new();

    /// <summary>"Contoso.COM." → "contoso.com"; "bücher.de" → "xn--bcher-kva.de"; null when not a valid domain.</summary>
    public static string? Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        var s = input.Trim().TrimEnd('.').ToLowerInvariant();
        if (s.StartsWith('@')) s = s[1..];
        try
        {
            s = Idn.GetAscii(s);
        }
        catch (ArgumentException)
        {
            return null;
        }
        return s.Length <= 253 && s.Contains('.') && Label().IsMatch(s) ? s : null;
    }

    /// <summary>The (normalised) domain part of an e-mail address, or null.</summary>
    public static string? OfEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return null;
        var at = email.LastIndexOf('@');
        return at > 0 && at < email.Length - 1 ? Normalize(email[(at + 1)..]) : null;
    }

    [GeneratedRegex("^(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\\.)+(?:[a-z]{2,63}|xn--[a-z0-9-]{1,59})$")]
    private static partial Regex Label();
}
