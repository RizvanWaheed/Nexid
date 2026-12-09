using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Tenant.Application.Abstractions;
using Nexid.Tenant.Application.Contracts;
using Nexid.Tenant.Application.Services;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>Handles <see cref="GetQueryTenantSettings"/> (GET <c>/api/admin/tenant</c>: Get tenant settings).</summary>
public sealed class GetQueryHandlerTenantSettings(ITenantContextTenancy tc, [FromKeyedServices(DataSourcesCqrs.Read)] ITenantDbContextAbstractions db, LicenseService license) : IQueryHandlerCqrs<GetQueryTenantSettings, TenantViewContracts>
{
    public async Task<TenantViewContracts> HandleAsync(GetQueryTenantSettings query, CancellationToken ct)
    {
        var t = await db.Tenants.AsNoTracking().Include(x => x.Parent).FirstAsync(x => x.Id == tc.Require().Id, ct);
        return new TenantViewContracts(t.Id, t.Slug, t.Name, t.Plan, t.Status, t.CreatedAt,
            t.Parent is null ? null : new TenantParentViewContracts(t.Parent.Id, t.Parent.Slug, t.Parent.Name),
            t.Branding, t.PasswordPolicy, t.SessionPolicy, t.Registration, await license.GetUsageAsync(t.Id, ct), t.Languages, t.SignInMethodsPolicy, t.Residency);
    }
}
