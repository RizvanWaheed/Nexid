using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Tenancy;

public static class TenantResolutionTenancy
{
    /// <summary>Resolves an active tenant from the slug in a protocol URL and makes it the current tenant (404 otherwise).</summary>
    public static async Task<TenantInfoTenancy> ResolveActiveAsync(string slug, ITenantDirectoryTenancy tenants, ITenantContextTenancy tenantContext, CancellationToken ct)
    {
        var tenant = await tenants.GetBySlugAsync(slug, ct);
        if (tenant is not { Status: TenantStatusDomain.Active }) throw new NotFoundExceptionDomain("Organisation");
        tenantContext.Set(tenant);
        return tenant;
    }
}
