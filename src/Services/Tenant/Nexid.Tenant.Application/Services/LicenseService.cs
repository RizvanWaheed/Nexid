using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Clients;
using Nexid.Auth.SharedKernel;
using Nexid.Tenant.Application.Abstractions;
using Nexid.Common.SharedKernel;

namespace Nexid.Tenant.Application.Services;

/// <summary>Plan usage. Active identities are counted (and enforced) by the Directory; child tenants here.</summary>
public sealed class LicenseService(ITenantDbContextAbstractions db, IDirectoryClientClientContracts directory)
{
    public async Task<LicenseUsageServices> GetUsageAsync(Guid tenantId, CancellationToken ct = default)
    {
        var tenant = await db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId, ct) ?? throw new NotFoundExceptionDomain("Tenant");
        var limits = tenant.Limits;
        var active = await directory.CountActiveAsync(tenantId, ct);
        var children = await db.Tenants.CountAsync(t => t.ParentTenantId == tenantId, ct);
        return new(tenant.Plan, active, limits.MaxActiveIdentities, children, limits.MaxChildTenants, limits);
    }

    public async Task EnsureCanCreateChildTenantAsync(Guid parentId, CancellationToken ct = default)
    {
        var parent = await db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == parentId, ct) ?? throw new NotFoundExceptionDomain("Tenant");
        if (parent.Limits.MaxChildTenants is not int max) return;
        if (await db.Tenants.CountAsync(t => t.ParentTenantId == parentId, ct) >= max)
            throw new PlanLimitExceptionDomain(max == 0 ? $"The {parent.Plan} plan does not include child tenants." : $"The {parent.Plan} plan allows {max} child tenants.");
    }
}
