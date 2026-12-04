namespace Nexid.Protocol.LdapServer.Application.Contracts;

public sealed record LdapBindRequestContracts(int Version, string Name, string? Password, string? SaslMechanism);
