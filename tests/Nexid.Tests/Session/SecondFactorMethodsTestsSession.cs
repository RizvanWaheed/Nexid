using Nexid.Auth.SharedKernel;
using Nexid.Session.Application.Services;

namespace Nexid.Tests.Session;

/// <summary>The second factors offered after the first one: enrolled methods, filtered by the organisation's policy.</summary>
public sealed class SecondFactorMethodsTestsSession
{
    private static readonly SignInMethodsPolicyDomain AllOn = new() { EmailMfa = true, SmsMfa = true, PushMfa = true };

    [Fact]
    public void Passkey_totp_push_sms_email_then_biometrics_in_a_stable_order()
    {
        var methods = SecondFactorMethodsServices.From(["biometric:iris", "email", "totp", "sms", "biometric:face", "push", "webauthn", "biometric:face"], ["pwd"], AllOn);
        Assert.Equal(new[] { "webauthn", "totp", "recovery", "push", "sms", "email", "biometric:face", "biometric:iris" }, methods);
    }

    [Fact]
    public void Methods_the_organisation_turned_off_are_not_offered()
    {
        var methods = SecondFactorMethodsServices.From(["email", "sms", "push", "totp"], ["pwd"], new SignInMethodsPolicyDomain { SmsMfa = true });
        Assert.Equal(new[] { "totp", "recovery", "sms" }, methods);
    }

    [Fact]
    public void A_second_factor_never_repeats_the_first_factors_channel()
    {
        Assert.Equal(new[] { "totp", "recovery" }, SecondFactorMethodsServices.From(["biometric:face", "biometric:fingerprint", "totp"], ["bio", "face"], AllOn));
        Assert.Equal(new[] { "sms" }, SecondFactorMethodsServices.From(["email", "sms"], ["otp", "email"], AllOn));
        Assert.Equal(new[] { "email" }, SecondFactorMethodsServices.From(["email"], ["pwd"], AllOn));
    }

    [Fact]
    public void Without_a_second_factor_nothing_is_offered()
    {
        Assert.Empty(SecondFactorMethodsServices.From(["password"], ["pwd"], AllOn));
        Assert.Empty(SecondFactorMethodsServices.From(["email", "sms", "push"], ["pwd"], new SignInMethodsPolicyDomain()));
    }
}
