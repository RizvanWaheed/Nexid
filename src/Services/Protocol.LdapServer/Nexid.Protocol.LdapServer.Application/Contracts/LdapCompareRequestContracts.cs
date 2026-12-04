namespace Nexid.Protocol.LdapServer.Application.Contracts;

public sealed record LdapCompareRequestContracts(string Dn, string Attribute, string Value);
