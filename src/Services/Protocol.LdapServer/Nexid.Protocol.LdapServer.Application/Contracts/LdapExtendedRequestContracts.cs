namespace Nexid.Protocol.LdapServer.Application.Contracts;

public sealed record LdapExtendedRequestContracts(string Oid, byte[]? Value)
{
    public const string StartTls = "1.3.6.1.4.1.1466.20037";
    public const string WhoAmI = "1.3.6.1.4.1.4203.1.11.3";
}
