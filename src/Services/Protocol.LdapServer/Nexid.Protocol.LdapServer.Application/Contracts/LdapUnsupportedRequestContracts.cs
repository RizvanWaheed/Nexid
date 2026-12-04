namespace Nexid.Protocol.LdapServer.Application.Contracts;

/// <summary>An operation the read-only server does not implement (modify, add, delete, modDN).</summary>
public sealed record LdapUnsupportedRequestContracts(int ApplicationTag);
