using System.Text.RegularExpressions;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Tenant.Application.Services;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>Handles <see cref="GetLicenseQueryTenantSettings"/> (GET <c>/api/admin/tenant/license</c>: Get plan and license).</summary>
public sealed class GetLicenseQueryHandlerTenantSettings(ITenantContextTenancy tc, LicenseService license) : IQueryHandlerCqrs<GetLicenseQueryTenantSettings, LicenseUsageServices>
{
    public Task<LicenseUsageServices> HandleAsync(GetLicenseQueryTenantSettings query, CancellationToken ct)
    {
        return license.GetUsageAsync(tc.Require().Id, ct);
    }
}
