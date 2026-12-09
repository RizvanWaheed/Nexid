using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.OAuth.Domain;

/// <summary>Rules for API resources: a canonical identifier, a name, and scopes that do not collide with Nexid's own.</summary>
public static class ApiResourcePolicy
{
    public const int MaxScopes = 50;

    /// <summary>Scopes Nexid defines itself; an API resource cannot claim them.</summary>
    private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
    {
        "openid", "profile", "email", "phone", "address", "roles", "offline_access", "groups", "tenant",
    };

    private static readonly string[] ReservedPrefixes = ["authz.", "biometrics.", "nexid."];

    /// <summary>Validates and normalises; returns the canonical identifier and the distinct scopes.</summary>
    public static (string Identifier, List<string> Scopes) Validate(string? identifier, string? name, IEnumerable<string>? scopes)
    {
        var canonical = ResourceIndicatorDomain.Normalize(identifier)
            ?? throw new DomainValidationExceptionDomain("The identifier must be an absolute https URI without query or fragment (http only for localhost), or a URN.");
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200) throw new DomainValidationExceptionDomain("Give the API a name of up to 200 characters.");
        var list = (scopes ?? []).Select(s => s.Trim()).Where(s => s.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        if (list.Count > MaxScopes) throw new DomainValidationExceptionDomain($"An API can define at most {MaxScopes} scopes.");
        if (list.FirstOrDefault(s => !ResourceIndicatorDomain.IsValidScope(s)) is { } bad)
            throw new DomainValidationExceptionDomain($"'{bad}' is not a valid scope: use letters, digits and . _ : - / (up to 100 characters).");
        if (list.FirstOrDefault(IsReserved) is { } reserved)
            throw new DomainValidationExceptionDomain($"'{reserved}' is reserved by Nexid and cannot be an API scope.");
        return (canonical, list);
    }

    /// <summary>An optional https URL (documentation, policy, terms) or null; throws when malformed.</summary>
    public static string? Url(string? value, string field)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || value.Trim().Length > 512)
            throw new DomainValidationExceptionDomain($"The {field} must be an https URL.");
        return uri.ToString();
    }

    public static bool IsReserved(string scope) =>
        Reserved.Contains(scope) || ReservedPrefixes.Any(p => scope.StartsWith(p, StringComparison.OrdinalIgnoreCase));
}
