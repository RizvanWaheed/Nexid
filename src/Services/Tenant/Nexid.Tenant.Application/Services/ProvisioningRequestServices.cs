using Nexid.Auth.SharedKernel;

namespace Nexid.Tenant.Application.Services;

public sealed record ProvisioningRequestServices(
    string Name,
    string Slug,
    SubscriptionPlanDomain Plan,
    Guid? ParentTenantId,
    string AdminEmail,
    string? AdminPassword,
    string? AdminDisplayName,
    bool AdminEmailConfirmed);
