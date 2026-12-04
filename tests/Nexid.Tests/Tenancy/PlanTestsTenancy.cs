using Nexid.Auth.SharedKernel;

namespace Nexid.Tests.Tenancy;

public sealed class PlanTestsTenancy
{
    [Fact]
    public void Plans_match_published_tiers()
    {
        Assert.Equal(5, PlanLimitsDomain.For(SubscriptionPlanDomain.Free).MaxActiveIdentities);
        Assert.False(PlanLimitsDomain.For(SubscriptionPlanDomain.Free).LdapConnectors);
        Assert.Equal(1000, PlanLimitsDomain.For(SubscriptionPlanDomain.Pro).MaxActiveIdentities);
        Assert.True(PlanLimitsDomain.For(SubscriptionPlanDomain.Pro).FederationConnectors);
        Assert.False(PlanLimitsDomain.For(SubscriptionPlanDomain.Pro).SiemWebhooks);
        Assert.Null(PlanLimitsDomain.For(SubscriptionPlanDomain.Enterprise).MaxActiveIdentities);
        Assert.True(PlanLimitsDomain.For(SubscriptionPlanDomain.Enterprise).SiemWebhooks);
    }
}
