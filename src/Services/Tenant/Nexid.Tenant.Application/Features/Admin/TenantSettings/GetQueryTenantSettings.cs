using System.Text.RegularExpressions;
using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Contracts;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>GET <c>/api/admin/tenant</c>: Get tenant settings.</summary>
public sealed record GetQueryTenantSettings : IQueryCqrs<TenantViewContracts>;
