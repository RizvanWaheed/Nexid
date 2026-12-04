using Nexid.Auth.Ldap.Domain;

namespace Nexid.Auth.Ldap.Application.Contracts;

public sealed record LdapConnectorInputContracts(string Name, string Host, int Port, bool UseSsl, bool IsActiveDirectory, string BindDn, string? BindPassword, string BaseDn,
    string UserFilter, string LoginAttribute, LdapAttributeMap AttributeMap, bool JitProvisioning, bool SyncGroups, bool DeprovisionMissing, int SyncIntervalMinutes, bool Enabled);
