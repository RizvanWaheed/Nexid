using System.Text.RegularExpressions;

namespace Nexid.Auth.SharedKernel;

/// <summary>Resource indicators (RFC 8707): what an API resource identifier and its scopes may look like.</summary>
public static partial class ResourceIndicatorDomain
{
    /// <summary>
    /// The canonical form of a resource identifier, or null when it is not one: an absolute <c>https</c> URI (<c>http</c>
    /// only for loopback hosts) without fragment, query or user information — or a URN. Scheme and host are lower-cased,
    /// default ports and a lone trailing slash are dropped, so <c>HTTPS://MCP.Example.com:443/</c> and
    /// <c>https://mcp.example.com</c> are the same resource.
    /// </summary>
    public static string? Normalize(string? identifier)
    {
        var value = identifier?.Trim();
        if (string.IsNullOrEmpty(value) || value.Length > 512) return null;
        if (value.StartsWith("urn:", StringComparison.OrdinalIgnoreCase))
            return value.Length > 4 && !value.Contains('#') && !value.Any(char.IsWhiteSpace) ? "urn:" + value[4..] : null;
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)) return null;
        if (!string.IsNullOrEmpty(uri.Fragment) || value.Contains('#') || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.UserInfo)) return null;
        var secure = uri.Scheme == Uri.UriSchemeHttps;
        if (!secure && !(uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback)) return null;
        var path = uri.AbsolutePath == "/" ? "" : uri.AbsolutePath;
        var port = uri.IsDefaultPort ? "" : ":" + uri.Port;
        return $"{uri.Scheme}://{uri.IdnHost.ToLowerInvariant()}{port}{path}";
    }

    /// <summary>
    /// Scope names an API resource may define: 1–100 characters of letters, digits and <c>. _ : - /</c> (so
    /// <c>mcp:tools</c>, <c>orders.read</c> and <c>files/write</c> are fine). Spaces and quotes are not.
    /// </summary>
    public static bool IsValidScope(string? scope) => scope is { Length: >= 1 and <= 100 } && ScopePattern().IsMatch(scope);

    [GeneratedRegex(@"^[A-Za-z0-9._:\-/]+$")]
    private static partial Regex ScopePattern();
}
