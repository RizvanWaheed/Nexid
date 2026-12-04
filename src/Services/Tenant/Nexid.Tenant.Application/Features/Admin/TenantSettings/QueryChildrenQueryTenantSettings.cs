using System.Text.RegularExpressions;
using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Contracts;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>GET <c>/api/admin/tenant/children</c>: List child tenants.</summary>
public sealed record QueryChildrenQueryTenantSettings : IQueryCqrs<List<ChildTenantViewContracts>>;
