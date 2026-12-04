namespace Nexid.Protocol.LdapServer.Application.Contracts;

/// <summary>Simple paged results (RFC 2696) request.</summary>
public sealed record LdapPagedControlContracts(int Size, byte[] Cookie);
