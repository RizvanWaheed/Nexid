namespace Nexid.Protocol.LdapServer.Domain.Filters;

/// <summary>RFC 4511 §4.5.1.7 search filter with three-valued evaluation (true, false, undefined = null).</summary>
public abstract record LdapFilter
{
    public abstract bool? Matches(DirectoryEntry entry);
}
