using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Contracts;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>GET <c>/api/admin/tenant/residency</c>: The organisation's data region and transfer rules.</summary>
public sealed record GetResidencyQueryTenantSettings : IQueryCqrs<ResidencyViewContracts>;
