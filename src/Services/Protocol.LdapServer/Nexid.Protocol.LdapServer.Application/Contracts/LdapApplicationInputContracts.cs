namespace Nexid.Protocol.LdapServer.Application.Contracts;

public sealed record LdapApplicationInputContracts(string Organization, List<string> ReleasedAttributes, bool UsersCanSearch);
