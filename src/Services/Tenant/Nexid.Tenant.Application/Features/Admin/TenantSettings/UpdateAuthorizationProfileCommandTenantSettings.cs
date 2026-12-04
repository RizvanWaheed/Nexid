using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Contracts;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>PUT <c>/api/admin/tenant/authorization</c>: Choose the access-control models and how entitlements reach applications.</summary>
public sealed record UpdateAuthorizationProfileCommandTenantSettings(AuthorizationProfileInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
