using Nexid.Authz.SharedKernel;

namespace Nexid.Authz.Rbac.Domain;

/// <summary><c>resourceType:action</c> with an optional <c>*</c> in either part.</summary>
public static class PermissionPattern
{
    public const string Wildcard = "*";

    public static bool IsValid(string? pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern)) return false;
        var colon = pattern.IndexOf(':');
        if (colon <= 0 || colon == pattern.Length - 1 || pattern.IndexOf(':', colon + 1) >= 0) return false;
        var type = pattern[..colon];
        var action = pattern[(colon + 1)..];
        return (type == Wildcard || Identifiers.IsType(type)) && (action == Wildcard || Identifiers.IsAction(action));
    }

    public static bool Matches(string pattern, string resourceType, string action)
    {
        var colon = pattern.IndexOf(':');
        if (colon <= 0) return false;
        var type = pattern.AsSpan(0, colon);
        var act = pattern.AsSpan(colon + 1);
        return (type.SequenceEqual(Wildcard) || type.SequenceEqual(resourceType))
            && (act.SequenceEqual(Wildcard) || act.SequenceEqual(action));
    }
}
