namespace Nexid.Protocol.LdapServer.Domain.Filters;

public sealed record AndFilter(IReadOnlyList<LdapFilter> Filters) : LdapFilter
{
    public override bool? Matches(DirectoryEntry entry)
    {
        var undefined = false;
        foreach (var f in Filters)
        {
            var r = f.Matches(entry);
            if (r == false) return false;
            if (r is null) undefined = true;
        }
        return undefined ? null : true;
    }
}
