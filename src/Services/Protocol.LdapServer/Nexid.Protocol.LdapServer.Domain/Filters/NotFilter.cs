namespace Nexid.Protocol.LdapServer.Domain.Filters;

public sealed record NotFilter(LdapFilter Inner) : LdapFilter
{
    public override bool? Matches(DirectoryEntry entry) => Inner.Matches(entry) is bool b ? !b : null;
}
