namespace Nexid.Session.Application.Services;

/// <summary>
/// The second factors a user can be offered, from the factor methods they have enrolled: passkey first, then TOTP (with
/// its recovery codes), then each enrolled biometric modality as <c>biometric:{modality}</c> in a stable order. After a
/// biometric first factor no biometric is offered again: a second biometric is not an independent factor.
/// </summary>
public static class SecondFactorMethodsServices
{
    public const string BiometricPrefix = "biometric:";

    public static IReadOnlyList<string> From(IReadOnlyCollection<string> factors, bool excludeBiometric)
    {
        var methods = new List<string>();
        if (factors.Contains("webauthn")) methods.Add("webauthn");
        if (factors.Contains("totp")) methods.AddRange(["totp", "recovery"]);
        if (!excludeBiometric)
            methods.AddRange(factors.Where(f => f.StartsWith(BiometricPrefix, StringComparison.Ordinal)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal));
        return methods;
    }
}
