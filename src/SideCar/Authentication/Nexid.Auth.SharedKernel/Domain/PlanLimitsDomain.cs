using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

/// <summary>
/// Commercial limits per plan. Free = 5 active identities; Pro = 1,000 + LDAP and federation;
/// Enterprise = unlimited + SIEM webhooks. Child tenants (hierarchy) are counted separately.
/// </summary>
[WireName("PlanLimits")]
public sealed record PlanLimitsDomain(int? MaxActiveIdentities, int? MaxChildTenants, bool LdapConnectors, bool FederationConnectors, bool SiemWebhooks)
{
    public static PlanLimitsDomain For(SubscriptionPlanDomain plan) => plan switch
    {
        SubscriptionPlanDomain.Free => new(5, 0, false, false, false),
        SubscriptionPlanDomain.Pro => new(1_000, 10, true, true, false),
        SubscriptionPlanDomain.Enterprise => new(null, null, true, true, true),
        _ => throw new ArgumentOutOfRangeException(nameof(plan), plan, null),
    };

    public bool Allows(PlanFeatureDomain feature) => feature switch
    {
        PlanFeatureDomain.LdapConnectors => LdapConnectors,
        PlanFeatureDomain.FederationConnectors => FederationConnectors,
        PlanFeatureDomain.SiemWebhooks => SiemWebhooks,
        _ => false,
    };
}
