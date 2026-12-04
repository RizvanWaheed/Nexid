namespace Nexid.Protocol.LdapServer.Domain.Filters;

public sealed record SubstringFilter(string Attribute, string? Initial, IReadOnlyList<string> Any, string? Final) : LdapFilter
{
    public override bool? Matches(DirectoryEntry entry) => DirectoryEntry.IsDnValued(Attribute) ? null : entry.Get(Attribute).Any(Match);

    private bool Match(string raw)
    {
        var value = DirectoryEntry.Fold(raw);
        var pos = 0;
        if (Initial is not null)
        {
            if (!value.StartsWith(DirectoryEntry.Fold(Initial), StringComparison.OrdinalIgnoreCase)) return false;
            pos = DirectoryEntry.Fold(Initial).Length;
        }
        foreach (var part in Any)
        {
            var p = DirectoryEntry.Fold(part);
            var idx = value.IndexOf(p, pos, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return false;
            pos = idx + p.Length;
        }
        if (Final is null) return true;
        var f = DirectoryEntry.Fold(Final);
        return value.Length - pos >= f.Length && value.EndsWith(f, StringComparison.OrdinalIgnoreCase);
    }
}
