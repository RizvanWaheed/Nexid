using System.Text.Json;
using Nexid.Auth.Security;
using Nexid.Bio.Contracts;
using Nexid.Bio.Domain;

namespace Nexid.Bio.Tests.Security;

/// <summary>Each modality service signs users in with its own amr only, at stage First or Second; the policy fails closed.</summary>
public sealed class SignInTestsSecurity
{
    private static FactorAssertionSecurity Assertion(string service, IReadOnlyList<string> amr, AssertionStageSecurity stage) =>
        new(TokenIssuersSecurity.For(service), "jti", Guid.NewGuid(), Guid.NewGuid(), amr, stage, null, DateTimeOffset.UtcNow.AddMinutes(2));

    [Fact]
    public void Every_modality_may_assert_its_own_amr_as_a_first_or_second_factor()
    {
        foreach (var route in ModalityRoutesDomain.All)
        {
            Assert.True(AssertionPolicySecurity.IsAllowed(Assertion(route.ServiceName, route.Amr, AssertionStageSecurity.First)), route.Slug);
            Assert.True(AssertionPolicySecurity.IsAllowed(Assertion(route.ServiceName, route.Amr, AssertionStageSecurity.Second)), route.Slug);
            Assert.False(AssertionPolicySecurity.IsAllowed(Assertion(route.ServiceName, route.Amr, AssertionStageSecurity.Complete)), route.Slug);
            Assert.False(AssertionPolicySecurity.IsAllowed(Assertion(route.ServiceName, ["bio", "pwd"], AssertionStageSecurity.First)), route.Slug);
        }
    }

    [Fact]
    public void A_modality_cannot_assert_another_modality()
    {
        var face = ModalityRoutesDomain.For(BiometricModalityDomain.Face);
        var fingerprint = ModalityRoutesDomain.For(BiometricModalityDomain.Fingerprint);
        Assert.False(AssertionPolicySecurity.IsAllowed(Assertion(face.ServiceName, fingerprint.Amr, AssertionStageSecurity.First)));
    }

    [Fact]
    public void The_policy_is_off_when_the_biometric_service_does_not_answer()
    {
        Assert.Equal(SignInPolicyContracts.Off, SignInPolicyContracts.Parse(null));
        using var off = JsonDocument.Parse("""{"enabled":false,"verify":true,"modalities":["face"]}""");
        Assert.False(SignInPolicyContracts.Parse(off.RootElement).Verify);
    }

    [Fact]
    public void The_policy_is_read_from_the_login_options()
    {
        using var doc = JsonDocument.Parse("""
            {"enabled":true,"verify":true,"mfa":false,"identify":true,"modalities":["face","iris"],
             "identifyModalities":["face"],"requireLiveness":false,"identifyMargin":0.08}
            """);
        var policy = SignInPolicyContracts.Parse(doc.RootElement);
        Assert.True(policy.Verify);
        Assert.False(policy.Mfa);
        Assert.True(policy.Identify);
        Assert.Equal(new[] { "face", "iris" }, policy.Modalities);
        Assert.Equal(new[] { "face" }, policy.IdentifyModalities);
        Assert.False(policy.RequireLiveness);
        Assert.Equal(0.08, policy.IdentifyMargin);
    }
}
