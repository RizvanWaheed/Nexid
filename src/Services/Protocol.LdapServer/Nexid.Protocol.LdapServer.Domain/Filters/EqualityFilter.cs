namespace Nexid.Protocol.LdapServer.Domain.Filters;

public sealed record EqualityFilter(string Attribute, string Value) : LdapFilter
{
    public override bool? Matches(DirectoryEntry entry) => entry.Get(Attribute).Any(v => DirectoryEntry.ValueEquals(Attribute, v, Value));
}
