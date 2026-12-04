using System.Text.RegularExpressions;

namespace Nexid.Tenant.Application.Services;

public static partial class SlugRulesServices
{
    private static readonly HashSet<string> Reserved = new(StringComparer.Ordinal)
    {
        "www", "api", "app", "admin", "login", "connect", "static", "assets", "auth", "id", "status", "docs", "mail", "portal", "signup", "internal", "health",
    };

    [GeneratedRegex("^[a-z0-9](?:[a-z0-9-]{1,61}[a-z0-9])$")]
    private static partial Regex Pattern();

    public static string Normalize(string? slug) => (slug ?? string.Empty).Trim().ToLowerInvariant();

    public static string? Validate(string slug)
    {
        if (!Pattern().IsMatch(slug)) return "Use 3-63 lowercase letters, digits or hyphens (not at the ends).";
        if (Reserved.Contains(slug)) return "This name is reserved.";
        return null;
    }
}
