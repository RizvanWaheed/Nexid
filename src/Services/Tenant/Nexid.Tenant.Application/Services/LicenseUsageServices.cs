using Nexid.Auth.SharedKernel;

namespace Nexid.Tenant.Application.Services;

public sealed record LicenseUsageServices(SubscriptionPlanDomain Plan, int ActiveIdentities, int? MaxActiveIdentities, int ChildTenants, int? MaxChildTenants, PlanLimitsDomain Limits);
