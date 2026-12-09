namespace Nexid.Auth.Otp.Application.Services;

/// <summary>Only same-origin relative paths are kept as the place to continue after a magic link (no open redirect).</summary>
public static class ReturnUrlServices
{
    public static string? Sanitize(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl) || returnUrl.Length > 2048) return null;
        var u = returnUrl.Trim();
        return u.StartsWith('/') && !u.StartsWith("//", StringComparison.Ordinal) && !u.StartsWith("/\\", StringComparison.Ordinal) && !u.Contains('\\') ? u : null;
    }
}
