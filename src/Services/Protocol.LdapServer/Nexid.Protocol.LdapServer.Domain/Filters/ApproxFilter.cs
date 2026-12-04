namespace Nexid.Protocol.LdapServer.Domain.Filters;

/// <summary>approxMatch: case- and whitespace-insensitive equality.</summary>
public sealed record ApproxFilter(string Attribute, string Value) : LdapFilter
{
    public override bool? Matches(DirectoryEntry entry) =>
        entry.Get(Attribute).Any(v => string.Equals(Strip(v), Strip(Value), StringComparison.OrdinalIgnoreCase));

    private static string Strip(string s) => string.Concat(s.Where(c => !char.IsWhiteSpace(c)));
}
