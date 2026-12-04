namespace Nexid.Protocol.LdapServer.Application.Contracts;

/// <summary>A decoded LDAPMessage. <see cref="Operation"/> is one of the Ldap*Request records.</summary>
public sealed record LdapMessageContracts(int MessageId, object Operation, IReadOnlyList<LdapControlContracts> Controls);
