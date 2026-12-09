namespace Nexid.AspNetCore.ResourceServer;

/// <summary><c>WWW-Authenticate</c> values (RFC 6750 §3, RFC 9728 §5.1).</summary>
public static class BearerChallenge
{
    /// <summary>401: where the metadata is, and why the token was refused if it was.</summary>
    public static string Unauthorized(string metadataUrl, string? error = null, string? description = null) =>
        Build(metadataUrl, error, description, null);

    /// <summary>403 with the scopes the request needs, so the client can ask the user for them (step-up).</summary>
    public static string InsufficientScope(string metadataUrl, IEnumerable<string> scopes) =>
        Build(metadataUrl, "insufficient_scope", "The access token does not have the scopes this request needs.", string.Join(' ', scopes));

    private static string Build(string metadataUrl, string? error, string? description, string? scope)
    {
        var parts = new List<string> { $"resource_metadata=\"{Quote(metadataUrl)}\"" };
        if (!string.IsNullOrEmpty(error)) parts.Add($"error=\"{Quote(error)}\"");
        if (!string.IsNullOrEmpty(description)) parts.Add($"error_description=\"{Quote(description)}\"");
        if (!string.IsNullOrEmpty(scope)) parts.Add($"scope=\"{Quote(scope)}\"");
        return "Bearer " + string.Join(", ", parts);
    }

    private static string Quote(string value) => value.Replace("\\", "\\\\").Replace("\"", "\\\"");
}
