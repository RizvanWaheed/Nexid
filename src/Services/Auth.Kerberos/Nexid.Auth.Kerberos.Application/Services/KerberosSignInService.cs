using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Kerberos.Application.Abstractions;
using Nexid.Auth.Kerberos.Application.Contracts;
using Nexid.Auth.Kerberos.Domain;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Kerberos.Application.Services;

/// <summary>
/// Integrated Windows Authentication: maps a Kerberos principal (validated by the SPNEGO handler against the keytab) to a
/// Nexid user of the tenant that owns the realm, and issues a first-factor assertion (amr kerberos).
/// </summary>
public sealed class KerberosSignInService(IKerberosDbContextAbstractions db, IDirectoryClientClientContracts directory, IAssertionIssuerSecurity assertions, IAuditPublisherAuditing audit)
{
    public async Task<KerberosSignInResultContracts> SignInAsync(TenantInfoTenancy tenant, string? identity, CancellationToken ct)
    {
        var principal = KerberosPrincipal.Parse(identity);
        if (principal is null) return new KerberosSignInResultContracts(null, "kerberos_unsupported");
        var realm = await db.Realms.AsNoTracking().FirstOrDefaultAsync(r => r.Realm == principal.Realm && r.Enabled, ct);
        if (realm is null)
        {
            await FailedAsync(principal, "realm_not_trusted", ct);
            return new KerberosSignInResultContracts(null, "kerberos_realm");
        }

        var login = realm.LoginFor(principal);
        var user = await directory.LookupAsync(login, ct);
        if (user is null)
        {
            await FailedAsync(principal, "no_account", ct);
            return new KerberosSignInResultContracts(null, "no_account");
        }
        if (user.Status != UserStatusDomain.Active) return new KerberosSignInResultContracts(null, "account_inactive");

        await audit.RecordAsync(new AuditEntryAuditing("user.login.kerberos")
        {
            ActorType = "user", ActorId = user.Id.ToString(), TargetType = "user", TargetId = user.Id.ToString(), Data = new { realm = realm.Realm },
        }, ct);
        return new KerberosSignInResultContracts(assertions.Issue(user.Id, tenant.Id, ["kerberos"], AssertionStageSecurity.First), null);
    }

    public async Task<KerberosLoginOptionsContracts> LoginOptionsAsync(TenantInfoTenancy tenant, CancellationToken ct) =>
        new(tenant.Limits.Allows(PlanFeatureDomain.LdapConnectors) && await db.Realms.AnyAsync(r => r.Enabled, ct));

    private Task FailedAsync(KerberosPrincipal principal, string reason, CancellationToken ct) =>
        audit.RecordAsync(new AuditEntryAuditing("user.login.failed", AuditOutcomeDomain.Failure) { Data = new { method = "kerberos", principal = principal.ToString(), reason } }, ct);
}
