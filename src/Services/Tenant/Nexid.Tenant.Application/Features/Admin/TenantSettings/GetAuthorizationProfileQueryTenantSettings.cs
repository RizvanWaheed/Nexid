using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Contracts;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>GET <c>/api/admin/tenant/authorization</c>: Access-control models and entitlement delivery of the organisation.</summary>
public sealed record GetAuthorizationProfileQueryTenantSettings : IQueryCqrs<AuthorizationProfileViewContracts>;
