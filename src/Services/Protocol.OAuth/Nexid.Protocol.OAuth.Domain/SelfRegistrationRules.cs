using Nexid.Auth.SharedKernel;

namespace Nexid.Protocol.OAuth.Domain;

/// <summary>
/// What a self-registered client may be (RFC 7591 metadata checks, applied to registrations and metadata documents):
/// public clients with PKCE only, authorization code (and refresh) only, https or loopback redirect URIs only.
/// </summary>
public static class SelfRegistrationRules
{
    public const string SourceAdmin = "admin";
    public const string SourceDynamic = "dynamic";
    public const string SourceMetadataDocument = "cimd";

    public const int MaxRedirectUris = 10;

    /// <summary>Scopes any self-registered client may ask for, besides those of API resources opened to them.</summary>
    public static readonly IReadOnlySet<string> BaseScopes = new HashSet<string>(StringComparer.Ordinal) { "openid", "profile", "email", "offline_access" };

    public static bool IsSelfRegistered(string source) => source is SourceDynamic or SourceMetadataDocument;

    /// <summary>The error (<c>invalid_redirect_uri</c> or <c>invalid_client_metadata</c>) and its description, or null when acceptable.</summary>
    public static (string Error, string Description)? Validate(IReadOnlyCollection<string>? redirectUris, IReadOnlyCollection<string>? grantTypes,
        IReadOnlyCollection<string>? responseTypes, string? tokenEndpointAuthMethod)
    {
        if (redirectUris is not { Count: > 0 }) return ("invalid_redirect_uri", "At least one redirect URI is required.");
        if (redirectUris.Count > MaxRedirectUris) return ("invalid_redirect_uri", $"At most {MaxRedirectUris} redirect URIs.");
        foreach (var uri in redirectUris)
            if (!IsAllowedRedirect(uri))
                return ("invalid_redirect_uri", $"'{uri}' is not allowed: use https, or http on a loopback address (127.0.0.1, [::1], localhost), without fragment.");
        if (tokenEndpointAuthMethod is not (null or "none"))
            return ("invalid_client_metadata", "Self-registered clients are public clients: token_endpoint_auth_method must be 'none' (PKCE is required).");
        if (grantTypes is { Count: > 0 } && grantTypes.Any(g => g is not ("authorization_code" or "refresh_token")))
            return ("invalid_client_metadata", "Only the authorization_code and refresh_token grant types are allowed.");
        if (responseTypes is { Count: > 0 } && responseTypes.Any(r => r != "code"))
            return ("invalid_client_metadata", "Only the 'code' response type is allowed.");
        return null;
    }

    /// <summary>https anywhere, or plain http on a loopback host (RFC 8252 §7.3 native apps); never a fragment or user info.</summary>
    public static bool IsAllowedRedirect(string? uri)
    {
        if (!Uri.TryCreate(uri, UriKind.Absolute, out var parsed) || !string.IsNullOrEmpty(parsed.Fragment) || uri!.Contains('#') || !string.IsNullOrEmpty(parsed.UserInfo))
            return false;
        return parsed.Scheme == Uri.UriSchemeHttps || (parsed.Scheme == Uri.UriSchemeHttp && parsed.IsLoopback);
    }

    /// <summary>
    /// A client ID metadata document URL: https, with a path, no query, fragment or user info (the draft's rules), and,
    /// when the organisation lists trusted domains, on one of them or a subdomain.
    /// </summary>
    public static bool IsMetadataDocumentUrl(string? clientId, IReadOnlyCollection<string>? trustedDomains = null)
    {
        if (!Uri.TryCreate(clientId, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps) return false;
        if (uri.AbsolutePath is "" or "/" || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment) || clientId!.Contains('#')
            || !string.IsNullOrEmpty(uri.UserInfo)) return false;
        if (trustedDomains is not { Count: > 0 }) return true;
        var host = uri.IdnHost.ToLowerInvariant();
        return trustedDomains.Select(d => d.Trim().TrimStart('.').ToLowerInvariant()).Where(d => d.Length > 0)
            .Any(d => host == d || host.EndsWith("." + d, StringComparison.Ordinal));
    }

    /// <summary>The scopes a self-registered client gets: what it asked for, limited to the base scopes and those of open resources.</summary>
    public static List<string> Scopes(string? requested, IReadOnlyCollection<string> resourceScopes)
    {
        var allowed = new HashSet<string>(BaseScopes, StringComparer.Ordinal);
        allowed.UnionWith(resourceScopes);
        var asked = (requested ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return (asked.Length == 0 ? allowed.Order(StringComparer.Ordinal) : asked.Where(allowed.Contains)).Distinct(StringComparer.Ordinal).ToList();
    }
}
