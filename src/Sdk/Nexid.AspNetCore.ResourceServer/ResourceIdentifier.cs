namespace Nexid.AspNetCore.ResourceServer;

/// <summary>Resource identifiers (RFC 8707) and where their metadata lives (RFC 9728 §3).</summary>
public static class ResourceIdentifier
{
    public const string WellKnown = "/.well-known/oauth-protected-resource";

    /// <summary>
    /// Canonical form, as Nexid compares identifiers: https (http only on loopback), no query, fragment or user info,
    /// lower-case scheme and host, no default port, no lone trailing slash. Null when it is not a valid identifier.
    /// </summary>
    public static string? Normalize(string? identifier)
    {
        var value = identifier?.Trim();
        if (string.IsNullOrEmpty(value) || !Uri.TryCreate(value, UriKind.Absolute, out var uri)) return null;
        if (value.Contains('#') || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.UserInfo)) return null;
        if (uri.Scheme != Uri.UriSchemeHttps && !(uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback)) return null;
        var path = uri.AbsolutePath == "/" ? "" : uri.AbsolutePath;
        var port = uri.IsDefaultPort ? "" : ":" + uri.Port;
        return $"{uri.Scheme}://{uri.IdnHost.ToLowerInvariant()}{port}{path}";
    }

    /// <summary>The path at which the API serves its metadata: the well-known prefix followed by the identifier's path.</summary>
    public static string MetadataPath(string identifier) => WellKnown + new Uri(identifier).AbsolutePath.TrimEnd('/');

    /// <summary>
    /// The metadata URL (RFC 9728 §3.1): the well-known suffix inserted between the host and the path, so
    /// <c>https://mcp.contoso.com/mcp</c> → <c>https://mcp.contoso.com/.well-known/oauth-protected-resource/mcp</c>.
    /// </summary>
    public static string MetadataUrl(string identifier)
    {
        var uri = new Uri(identifier);
        return uri.GetLeftPart(UriPartial.Authority) + MetadataPath(identifier);
    }
}
