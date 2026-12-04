using Nexid.Auth.SharedKernel;

namespace Nexid.Tenant.Application.Contracts;

public sealed record SignupTenantViewContracts(Guid Id, string Slug, string Name, SubscriptionPlanDomain Plan);
