namespace Nexid.Protocol.LdapServer.Application.Contracts;

public sealed record LdapExtendedResponseContracts(LdapOperationResultContracts Result, string? Name, byte[]? Value);
