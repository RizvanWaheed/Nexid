using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Kerberos.Application.Abstractions;
using Nexid.Auth.Kerberos.Application.Contracts;
using Nexid.Auth.Kerberos.Domain;
using Nexid.Auth.Auditing;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Kerberos.Application.Services;

public sealed class RealmAdminService(IKerberosDbContextAbstractions db, ITenantContextTenancy tenantContext, IAuditPublisherAuditing audit)
{
    public async Task<IReadOnlyList<RealmViewContracts>> ListAsync(CancellationToken ct) =>
        (await db.Realms.AsNoTracking().OrderBy(r => r.Realm).ToListAsync(ct)).Select(View).ToList();

    public async Task<RealmViewContracts> CreateAsync(RealmInputContracts input, CancellationToken ct)
    {
        tenantContext.Require().EnsureFeature(PlanFeatureDomain.LdapConnectors);
        var realm = new KerberosRealm { TenantId = tenantContext.Require().Id, Realm = input.Realm };
        await ApplyAsync(realm, input, ct);
        db.Realms.Add(realm);
        audit.Enqueue(new AuditEntryAuditing("admin.kerberos_realm.created") { TargetType = "kerberos_realm", TargetId = realm.Id.ToString(), Data = new { realm.Realm } });
        await db.SaveChangesAsync(ct);
        return View(realm);
    }

    public async Task<RealmViewContracts> UpdateAsync(Guid id, RealmInputContracts input, CancellationToken ct)
    {
        var realm = await db.Realms.FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw new NotFoundExceptionDomain("Realm");
        await ApplyAsync(realm, input, ct);
        audit.Enqueue(new AuditEntryAuditing("admin.kerberos_realm.updated")
        {
            TargetType = "kerberos_realm", TargetId = id.ToString(), Data = new { realm.Realm, mapping = realm.UserMapping.ToString(), realm.Enabled },
        });
        await db.SaveChangesAsync(ct);
        return View(realm);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var realm = await db.Realms.FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw new NotFoundExceptionDomain("Realm");
        db.Realms.Remove(realm);
        audit.Enqueue(new AuditEntryAuditing("admin.kerberos_realm.deleted") { TargetType = "kerberos_realm", TargetId = id.ToString(), Data = new { realm.Realm } });
        await db.SaveChangesAsync(ct);
    }

    private async Task ApplyAsync(KerberosRealm realm, RealmInputContracts input, CancellationToken ct)
    {
        realm.Realm = input.Realm;
        realm.UserMapping = input.UserMapping;
        realm.EmailDomain = input.EmailDomain;
        realm.Enabled = input.Enabled;
        realm.Validate();
        // A realm maps to exactly one tenant across the platform.
        if (await db.Realms.IgnoreQueryFilters().AnyAsync(r => r.Id != realm.Id && r.Realm == realm.Realm, ct))
            throw new ConflictExceptionDomain($"The realm {realm.Realm} is already registered.");
    }

    private static RealmViewContracts View(KerberosRealm r) => new(r.Id, r.Realm, r.UserMapping, r.EmailDomain, r.Enabled, r.CreatedAt);
}
