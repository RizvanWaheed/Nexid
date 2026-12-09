using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Tenancy;

/// <summary>Tenant snapshot published by the Tenant service and cached by every other service.</summary>
public sealed record TenantInfoTenancy(
    Guid Id,
    string Slug,
    string Name,
    Guid? ParentTenantId,
    SubscriptionPlanDomain Plan,
    TenantStatusDomain Status,
    TenantBrandingDomain Branding,
    PasswordPolicyDomain PasswordPolicy,
    SessionPolicyDomain SessionPolicy,
    RegistrationPolicyDomain Registration,
    LocalizationPolicyDomain? Localization = null,
    SignInMethodsPolicyDomain? SignIn = null,
    DataResidencyPolicyDomain? Residency = null)
{
    /// <summary>One-time-code, link and push methods (null on rows written before 1.7: all off).</summary>
    public SignInMethodsPolicyDomain SignInMethods => SignIn ?? new SignInMethodsPolicyDomain();
    public DataResidencyPolicyDomain DataResidency => Residency ?? new DataResidencyPolicyDomain();

    public PlanLimitsDomain Limits => PlanLimitsDomain.For(Plan);

    /// <summary>Languages offered by the tenant (snapshots cached before 1.2 carry none: all languages, English default).</summary>
    public LocalizationPolicyDomain Languages => Localization ?? new LocalizationPolicyDomain();

    public void EnsureFeature(PlanFeatureDomain feature)
    {
        if (!Limits.Allows(feature)) throw new PlanLimitExceptionDomain($"{feature} is not included in the {Plan} plan.");
    }
}
