using Nexid.Common.SharedKernel;

namespace Nexid.Authz.SharedKernel;

/// <summary>
/// A principal as <c>type:id</c> (<c>user:7c1e…</c>, <c>group:engineering</c>, <c>client:billing-api</c>). Types are lower-case
/// identifiers; ids are opaque (Nexid user ids, group slugs, client ids) and may not contain whitespace or <c>#</c>.
/// </summary>
public readonly record struct SubjectKey(string Type, string Id)
{
    public const string User = "user";
    public const string Group = "group";
    public const string Client = "client";

    public override string ToString() => $"{Type}:{Id}";

    public static SubjectKey Parse(string value)
    {
        if (TryParse(value, out var key)) return key;
        throw new DomainValidationExceptionDomain($"'{value}' is not a subject of the form type:id.");
    }

    public static bool TryParse(string? value, out SubjectKey key)
    {
        key = default;
        if (string.IsNullOrWhiteSpace(value)) return false;
        var colon = value.IndexOf(':');
        if (colon <= 0 || colon == value.Length - 1) return false;
        var type = value[..colon];
        var id = value[(colon + 1)..];
        if (!Identifiers.IsType(type) || !Identifiers.IsId(id)) return false;
        key = new SubjectKey(type, id);
        return true;
    }
}

/// <summary>Shared lexical rules for type names, relation names and object ids.</summary>
public static class Identifiers
{
    public const int MaxTypeLength = 64;
    public const int MaxIdLength = 256;

    /// <summary>Lower-case letter, then lower-case letters, digits or '_' (e.g. <c>document</c>, <c>repo_branch</c>).</summary>
    public static bool IsType(string? s) =>
        !string.IsNullOrEmpty(s) && s.Length <= MaxTypeLength && s[0] is >= 'a' and <= 'z'
        && s.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '_');

    /// <summary>1–256 printable characters without whitespace, '#', ':' at the start, or control characters.</summary>
    public static bool IsId(string? s) =>
        !string.IsNullOrEmpty(s) && s.Length <= MaxIdLength && s.All(c => !char.IsWhiteSpace(c) && !char.IsControl(c) && c != '#');

    /// <summary>Action / permission names: <c>read</c>, <c>approve_invoice</c>, <c>repo.push</c>.</summary>
    public static bool IsAction(string? s) =>
        !string.IsNullOrEmpty(s) && s.Length <= MaxTypeLength && s[0] is >= 'a' and <= 'z'
        && s.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '_' or '.' or '-');
}
