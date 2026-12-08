using Nexid.Auth.Federation.Application.Contracts;
using Nexid.Auth.Federation.Application.Features.Admin;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;
using Nexid.Common.SharedKernel;

namespace Nexid.Tests.Federation;

/// <summary>Validation of external identity providers: enterprise OIDC is a paid feature and needs an HTTPS issuer.</summary>
public sealed class IdentityProviderTestsFederation
{
    private static TenantInfoTenancy Organisation(SubscriptionPlanDomain plan) =>
        new(Guid.NewGuid(), "acme", "Acme", null, plan, TenantStatusDomain.Active, new(), new(), new(), new());

    private static ProviderInputContracts Input(ExternalProviderKindDomain kind, string? authority = null, string name = "Corp", string clientId = "client") =>
        new(kind, name, clientId, "secret", null, authority, null, null, null, true, true, false, null);

    [Fact]
    public void Social_providers_need_a_name_and_a_client_id_on_any_plan()
    {
        AdminIdentityProviderSupportAdmin.Validate(Input(ExternalProviderKindDomain.Google), Organisation(SubscriptionPlanDomain.Free));
        Assert.Throws<DomainValidationExceptionDomain>(() =>
            AdminIdentityProviderSupportAdmin.Validate(Input(ExternalProviderKindDomain.GitHub, clientId: " "), Organisation(SubscriptionPlanDomain.Free)));
        Assert.Throws<DomainValidationExceptionDomain>(() =>
            AdminIdentityProviderSupportAdmin.Validate(Input(ExternalProviderKindDomain.Microsoft, name: ""), Organisation(SubscriptionPlanDomain.Free)));
    }

    [Fact]
    public void Enterprise_oidc_is_not_in_the_free_plan()
    {
        Assert.Throws<PlanLimitExceptionDomain>(() =>
            AdminIdentityProviderSupportAdmin.Validate(Input(ExternalProviderKindDomain.Oidc, "https://login.corp.example"), Organisation(SubscriptionPlanDomain.Free)));
        AdminIdentityProviderSupportAdmin.Validate(Input(ExternalProviderKindDomain.Oidc, "https://login.corp.example"), Organisation(SubscriptionPlanDomain.Pro));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("login.corp.example")]
    [InlineData("http://login.corp.example")]
    public void Enterprise_oidc_needs_an_https_issuer(string? authority) =>
        Assert.Throws<DomainValidationExceptionDomain>(() =>
            AdminIdentityProviderSupportAdmin.Validate(Input(ExternalProviderKindDomain.Oidc, authority), Organisation(SubscriptionPlanDomain.Enterprise)));
}
