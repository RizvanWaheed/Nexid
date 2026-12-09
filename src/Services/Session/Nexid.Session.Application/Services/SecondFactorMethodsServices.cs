using Nexid.Auth.SharedKernel;

namespace Nexid.Session.Application.Services;

/// <summary>
/// The second factors a user can be offered, from the factor methods they have enrolled and the organisation's policy:
/// passkey, then TOTP (with its recovery codes), then push approval, SMS and e-mail codes (when the organisation allows
/// them), then each enrolled biometric modality as <c>biometric:{modality}</c> in a stable order. A second factor never
/// repeats the first factor's channel: no biometric after a biometric, no e-mail code after an e-mail link or code.
/// </summary>
public static class SecondFactorMethodsServices
{
    public const string BiometricPrefix = "biometric:";

    public static IReadOnlyList<string> From(IReadOnlyCollection<string> factors, IReadOnlyCollection<string> firstFactorAmr, SignInMethodsPolicyDomain policy)
    {
        var methods = new List<string>();
        if (factors.Contains("webauthn")) methods.Add("webauthn");
        if (factors.Contains("totp")) methods.AddRange(["totp", "recovery"]);
        if (policy.PushMfa && factors.Contains("push")) methods.Add("push");
        if (policy.SmsMfa && factors.Contains("sms")) methods.Add("sms");
        if (policy.EmailMfa && factors.Contains("email") && !firstFactorAmr.Contains("email")) methods.Add("email");
        if (!firstFactorAmr.Contains("bio"))
            methods.AddRange(factors.Where(f => f.StartsWith(BiometricPrefix, StringComparison.Ordinal)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal));
        return methods;
    }
}
