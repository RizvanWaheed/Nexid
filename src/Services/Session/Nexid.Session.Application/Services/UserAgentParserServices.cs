namespace Nexid.Session.Application.Services;

/// <summary>Lightweight device labelling for the session list ("Chrome on Windows").</summary>
public static class UserAgentParserServices
{
    public static string Describe(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent)) return "Unknown device";
        var ua = userAgent;
        var os = ua switch
        {
            _ when ua.Contains("iPhone", StringComparison.OrdinalIgnoreCase) => "iPhone",
            _ when ua.Contains("iPad", StringComparison.OrdinalIgnoreCase) => "iPad",
            _ when ua.Contains("Android", StringComparison.OrdinalIgnoreCase) => "Android",
            _ when ua.Contains("Windows", StringComparison.OrdinalIgnoreCase) => "Windows",
            _ when ua.Contains("Mac OS X", StringComparison.OrdinalIgnoreCase) || ua.Contains("Macintosh", StringComparison.OrdinalIgnoreCase) => "macOS",
            _ when ua.Contains("CrOS", StringComparison.OrdinalIgnoreCase) => "ChromeOS",
            _ when ua.Contains("Linux", StringComparison.OrdinalIgnoreCase) => "Linux",
            _ => "Unknown OS",
        };
        var browser = ua switch
        {
            _ when ua.Contains("Edg/", StringComparison.Ordinal) => "Edge",
            _ when ua.Contains("OPR/", StringComparison.Ordinal) => "Opera",
            _ when ua.Contains("Firefox/", StringComparison.Ordinal) => "Firefox",
            _ when ua.Contains("Chrome/", StringComparison.Ordinal) || ua.Contains("CriOS/", StringComparison.Ordinal) => "Chrome",
            _ when ua.Contains("Safari/", StringComparison.Ordinal) => "Safari",
            _ => "Browser",
        };
        return $"{browser} on {os}";
    }
}
