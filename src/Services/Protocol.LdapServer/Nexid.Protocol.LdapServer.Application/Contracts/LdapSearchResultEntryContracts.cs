namespace Nexid.Protocol.LdapServer.Application.Contracts;

public sealed record LdapSearchResultEntryContracts(string Dn, IReadOnlyList<KeyValuePair<string, IReadOnlyList<string>>> Attributes);
