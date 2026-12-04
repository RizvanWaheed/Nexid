namespace Nexid.Protocol.LdapServer.Application.Contracts;

public sealed record LdapControlContracts(string Oid, bool Critical, byte[]? Value)
{
    public const string PagedResults = "1.2.840.113556.1.4.319";
}
