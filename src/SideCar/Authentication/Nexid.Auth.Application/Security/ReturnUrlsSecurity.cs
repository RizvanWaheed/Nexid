namespace Nexid.Auth.Security;

public static class ReturnUrlsSecurity
{
    /// <summary>Only same-origin relative paths are accepted as post-login destinations (open-redirect protection).</summary>
    public static string Safe(string? returnUrl, string fallback = "/account")
    {
        if (string.IsNullOrEmpty(returnUrl)) return fallback;
        if (!returnUrl.StartsWith('/') || returnUrl.StartsWith("//", StringComparison.Ordinal) || returnUrl.StartsWith("/\\", StringComparison.Ordinal))
            return fallback;
        return returnUrl;
    }
}
