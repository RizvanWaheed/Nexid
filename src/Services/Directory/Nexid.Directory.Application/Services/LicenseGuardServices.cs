using Microsoft.EntityFrameworkCore;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;
using Nexid.Directory.Application.Abstractions;

namespace Nexid.Directory.Application.Services;

/// <summary>Active-identity limit of the plan, enforced on every activation path (create, JIT, sync, reactivation).</summary>
public sealed class LicenseGuardServices(IDirectoryDbContextAbstractions db, ITenantContextTenancy tenantContext)
{
    public async Task EnsureCanActivateAsync(CancellationToken ct)
    {
        var tenant = tenantContext.Require();
        if (tenant.Limits.MaxActiveIdentities is not int max) return;
        var active = await db.Users.CountAsync(u => u.Status == UserStatusDomain.Active, ct);
        if (active >= max)
            throw new PlanLimitExceptionDomain($"The {tenant.Plan} plan allows {max:N0} active identities. Upgrade the plan or deactivate users.");
    }
}
