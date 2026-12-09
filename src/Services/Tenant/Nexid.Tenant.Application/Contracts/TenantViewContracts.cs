using Nexid.Auth.SharedKernel;
using Nexid.Tenant.Application.Services;

namespace Nexid.Tenant.Application.Contracts;

public sealed record TenantViewContracts(Guid Id, string Slug, string Name, SubscriptionPlanDomain Plan, TenantStatusDomain Status, DateTimeOffset CreatedAt, TenantParentViewContracts? Parent,
    TenantBrandingDomain Branding, PasswordPolicyDomain PasswordPolicy, SessionPolicyDomain SessionPolicy, RegistrationPolicyDomain Registration, LicenseUsageServices License,
    LocalizationPolicyDomain Localization, SignInMethodsPolicyDomain SignInMethods, DataResidencyPolicyDomain Residency);
