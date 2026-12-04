using System.Text.RegularExpressions;
using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Services;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>GET <c>/api/admin/tenant/license</c>: Get plan and license.</summary>
public sealed record GetLicenseQueryTenantSettings : IQueryCqrs<LicenseUsageServices>;
