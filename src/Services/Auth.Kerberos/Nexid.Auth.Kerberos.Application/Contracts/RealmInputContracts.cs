using Nexid.Auth.Kerberos.Domain;

namespace Nexid.Auth.Kerberos.Application.Contracts;

public sealed record RealmInputContracts(string Realm, KerberosUserMapping UserMapping, string? EmailDomain, bool Enabled);
