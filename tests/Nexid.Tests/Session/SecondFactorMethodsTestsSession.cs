using Nexid.Session.Application.Services;

namespace Nexid.Tests.Session;

/// <summary>The second factors offered after the first one, biometric modalities included.</summary>
public sealed class SecondFactorMethodsTestsSession
{
    [Fact]
    public void Passkey_then_totp_with_recovery_then_biometrics_in_a_stable_order()
    {
        var methods = SecondFactorMethodsServices.From(["biometric:iris", "totp", "biometric:face", "webauthn", "biometric:face"], excludeBiometric: false);
        Assert.Equal(new[] { "webauthn", "totp", "recovery", "biometric:face", "biometric:iris" }, methods);
    }

    [Fact]
    public void A_biometric_is_not_offered_after_a_biometric_first_factor()
    {
        var methods = SecondFactorMethodsServices.From(["biometric:face", "biometric:fingerprint", "totp"], excludeBiometric: true);
        Assert.Equal(new[] { "totp", "recovery" }, methods);
    }

    [Fact]
    public void Without_a_second_factor_nothing_is_offered()
    {
        Assert.Empty(SecondFactorMethodsServices.From(["password"], excludeBiometric: false));
        Assert.Empty(SecondFactorMethodsServices.From(["biometric:face"], excludeBiometric: true));
    }
}
