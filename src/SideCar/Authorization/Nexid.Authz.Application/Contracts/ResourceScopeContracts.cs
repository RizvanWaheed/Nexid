using System.Text.Json;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Contracts;

/// <summary>
/// Hierarchical scope of a resource for scoped role assignments and group grants: <c>/</c> (everything),
/// <c>/org/acme</c>, <c>/org/acme/project/42</c>. Taken from the resource property <c>scope</c> when present, otherwise
/// <c>/{type}/{id}</c>. An assignment at scope S applies to every resource whose scope is S or below S.
/// </summary>
public static class ResourceScopeContracts
{
    public const string Root = "/";

    public static string Of(AccessResourceContracts resource) =>
        resource.Properties is { } p && p.TryGetValue("scope", out var s) && s.ValueKind == JsonValueKind.String && Normalize(s.GetString()) is { } scope
            ? scope
            : $"/{resource.Type}/{resource.Id}";

    /// <summary>Canonical form: leading '/', no trailing '/', no empty segments; null when invalid.</summary>
    public static string? Normalize(string? scope)
    {
        if (string.IsNullOrWhiteSpace(scope)) return null;
        var segments = scope.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Any(x => x is "." or ".." || x.Any(char.IsWhiteSpace))) return null;
        return segments.Length == 0 ? Root : "/" + string.Join('/', segments);
    }

    /// <summary>True when <paramref name="assignment"/> covers <paramref name="target"/> (equal, or an ancestor on segment boundaries).</summary>
    public static bool Covers(string assignment, string target) =>
        assignment == Root
        || target == assignment
        || (target.StartsWith(assignment, StringComparison.Ordinal) && target.Length > assignment.Length && target[assignment.Length] == '/');

    /// <summary>Every scope that covers <paramref name="target"/>: <c>/</c>, <c>/org</c>, <c>/org/acme</c>, … <paramref name="target"/>.</summary>
    public static IReadOnlyList<string> Ancestors(string target)
    {
        var result = new List<string> { Root };
        var segments = target.Split('/', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 1; i <= segments.Length; i++) result.Add("/" + string.Join('/', segments.Take(i)));
        return result;
    }
}

/// <summary>Opaque offset cursor for management lists.</summary>
public static class OffsetCursorContracts
{
    public static string? Next(int offset, int taken, bool more) => more ? Convert.ToBase64String(BitConverter.GetBytes(offset + taken)) : null;

    public static int Decode(string? cursor)
    {
        if (string.IsNullOrWhiteSpace(cursor)) return 0;
        try
        {
            var bytes = Convert.FromBase64String(cursor);
            return bytes.Length == 4 && BitConverter.ToInt32(bytes) is var n and >= 0 ? n : throw new FormatException();
        }
        catch (FormatException)
        {
            throw new Nexid.Common.SharedKernel.DomainValidationExceptionDomain("Invalid cursor.");
        }
    }
}
