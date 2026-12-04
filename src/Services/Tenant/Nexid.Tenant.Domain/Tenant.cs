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

    public PlanLimitsDomain Limits => PlanLimitsDomain.For(Plan);
}
