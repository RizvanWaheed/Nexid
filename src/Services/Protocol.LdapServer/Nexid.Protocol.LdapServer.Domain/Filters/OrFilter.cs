namespace Nexid.Protocol.LdapServer.Domain.Filters;

public sealed record OrFilter(IReadOnlyList<LdapFilter> Filters) : LdapFilter
{
    public override bool? Matches(DirectoryEntry entry)
    {
        var undefined = false;
        foreach (var f in Filters)
        {
            var r = f.Matches(entry);
            if (r == true) return true;
            if (r is null) undefined = true;
        }
        return undefined ? null : false;
    }
}
