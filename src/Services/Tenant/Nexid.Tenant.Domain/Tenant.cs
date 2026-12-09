using Nexid.Auth.SharedKernel;

namespace Nexid.Tenant.Domain;

public sealed class Tenant
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public required string Slug { get; set; }
    public required string Name { get; set; }
    public Guid? ParentTenantId { get; set; }
    public Tenant? Parent { get; set; }
    public List<Tenant> Children { get; set; } = [];
    public SubscriptionPlanDomain Plan { get; set; } = SubscriptionPlanDomain.Free;
    public TenantStatusDomain Status { get; set; } = TenantStatusDomain.Active;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public TenantBrandingDomain Branding { get; set; } = new();
    public PasswordPolicyDomain PasswordPolicy { get; set; } = new();
    public SessionPolicyDomain SessionPolicy { get; set; } = new();
    public RegistrationPolicyDomain Registration { get; set; } = new();
    /// <summary>Null on rows created before 1.2 (column added by the start-up schema upgrade); read through <see cref="Languages"/>.</summary>
    public LocalizationPolicyDomain? Localization { get; set; } = new();

    public LocalizationPolicyDomain Languages => Localization ?? new LocalizationPolicyDomain();

    /// <summary>One-time codes, links and push (1.7; null on older rows, read through <see cref="SignInMethodsPolicy"/>).</summary>
    public SignInMethodsPolicyDomain? SignInMethods { get; set; } = new();
    /// <summary>Region and transfer rules (1.7; null on older rows, read through <see cref="Residency"/>).</summary>
    public DataResidencyPolicyDomain? DataResidency { get; set; } = new();

    public SignInMethodsPolicyDomain SignInMethodsPolicy => SignInMethods ?? new SignInMethodsPolicyDomain();
    public DataResidencyPolicyDomain Residency => DataResidency ?? new DataResidencyPolicyDomain();

    public PlanLimitsDomain Limits => PlanLimitsDomain.For(Plan);
}
