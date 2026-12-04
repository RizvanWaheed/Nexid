namespace Nexid.Protocol.LdapServer.Application.Contracts;

/// <summary>What to configure in the LDAP client application.</summary>
public sealed record LdapConnectionInfoContracts(string Host, int? LdapPort, int? LdapsPort, bool StartTls, bool TlsRequiredForBind, string BaseDn, string UsersDn,
    string GroupsDn, string UserDnTemplate, string UserFilter, string GroupFilter, string MfaHint);
