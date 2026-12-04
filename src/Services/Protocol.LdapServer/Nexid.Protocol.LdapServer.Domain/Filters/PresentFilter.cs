namespace Nexid.Protocol.LdapServer.Domain.Filters;

public sealed record PresentFilter(string Attribute) : LdapFilter
{
    public override bool? Matches(DirectoryEntry entry) => entry.Has(Attribute);
}
