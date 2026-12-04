using Nexid.Auth.Kerberos.Domain;

namespace Nexid.Auth.Kerberos.Application.Contracts;

public sealed record RealmViewContracts(Guid Id, string Realm, KerberosUserMapping UserMapping, string? EmailDomain, bool Enabled, DateTimeOffset CreatedAt);
