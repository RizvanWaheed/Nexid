using Nexid.Auth;
using Nexid.Auth.Security;

namespace Nexid.Tests.Security;

/// <summary>A defect in one authentication-method service must not let it mint another factor.</summary>
public sealed class AssertionPolicyTestsSecurity
{
    private static FactorAssertionSecurity Assertion(string service, AssertionStageSecurity stage, params string[] amr) =>
        new(InternalTokenServiceSecurity.IssuerFor(service), "jti", Guid.NewGuid(), Guid.NewGuid(), amr, stage, null, DateTimeOffset.UtcNow.AddMinutes(1));

    [Theory]
    [InlineData(ServiceNames.Password, AssertionStageSecurity.First, new[] { "pwd" }, true)]
    [InlineData(ServiceNames.Password, AssertionStageSecurity.First, new[] { "pwd", "otp" }, false)]
    [InlineData(ServiceNames.Password, AssertionStageSecurity.Second, new[] { "pwd" }, false)]
    [InlineData(ServiceNames.Ldap, AssertionStageSecurity.First, new[] { "pwd", "ldap" }, true)]
    [InlineData(ServiceNames.Federation, AssertionStageSecurity.First, new[] { "fed", "enterprise" }, true)]
    [InlineData(ServiceNames.Federation, AssertionStageSecurity.First, new[] { "fed", "mfa" }, false)]
    [InlineData(ServiceNames.Totp, AssertionStageSecurity.Second, new[] { "otp" }, true)]
    [InlineData(ServiceNames.Totp, AssertionStageSecurity.First, new[] { "otp" }, false)]
    [InlineData(ServiceNames.Passkey, AssertionStageSecurity.Complete, new[] { "hwk", "mfa" }, true)]
    [InlineData(ServiceNames.Directory, AssertionStageSecurity.First, new[] { "pwd" }, false)]
    [InlineData(ServiceNames.BioFace, AssertionStageSecurity.First, new[] { "bio", "face" }, true)]
    [InlineData(ServiceNames.BioFingerprint, AssertionStageSecurity.Second, new[] { "bio", "fpt" }, true)]
    [InlineData(ServiceNames.BioGait, AssertionStageSecurity.First, new[] { "bio" }, true)]
    [InlineData(ServiceNames.BioFace, AssertionStageSecurity.Complete, new[] { "bio", "face" }, false)] // never a full sign-in alone
    [InlineData(ServiceNames.BioFace, AssertionStageSecurity.First, new[] { "bio", "fpt" }, false)]     // only its own modality
    [InlineData(ServiceNames.BioIris, AssertionStageSecurity.First, new[] { "bio", "pwd" }, false)]
    [InlineData(ServiceNames.BioFace, AssertionStageSecurity.Second, new[] { "bio", "mfa" }, false)]
    [InlineData(ServiceNames.Biometric, AssertionStageSecurity.First, new[] { "bio", "face" }, false)]  // the policy service signs no one in
    public void Enforces_issuer_amr_and_stage(string service, AssertionStageSecurity stage, string[] amr, bool allowed) =>
        Assert.Equal(allowed, AssertionPolicySecurity.IsAllowed(Assertion(service, stage, amr)));

    [Fact]
    public void Empty_amr_is_rejected() =>
        Assert.False(AssertionPolicySecurity.IsAllowed(Assertion(ServiceNames.Password, AssertionStageSecurity.First)));
}
