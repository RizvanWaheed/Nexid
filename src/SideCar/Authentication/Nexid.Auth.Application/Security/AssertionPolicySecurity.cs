namespace Nexid.Auth.Security;

/// <summary>
/// Which authentication-method service may assert which RFC 8176 "amr" values and stages. The Session service
/// rejects any assertion outside this map, so a defect in one factor service cannot mint another factor.
/// </summary>
public static class AssertionPolicySecurity
{
    private static HashSet<AssertionStageSecurity> Biometric => [AssertionStageSecurity.First, AssertionStageSecurity.Second];

    private static readonly Dictionary<string, (HashSet<string> Amr, HashSet<AssertionStageSecurity> Stages)> Map = new(StringComparer.Ordinal)
    {
        [TokenIssuersSecurity.For(ServiceNames.Password)] = (["pwd"], [AssertionStageSecurity.First]),
        [TokenIssuersSecurity.For(ServiceNames.Ldap)] = (["pwd", "ldap"], [AssertionStageSecurity.First]),
        [TokenIssuersSecurity.For(ServiceNames.Federation)] = (["fed", "social", "enterprise"], [AssertionStageSecurity.First]),
        [TokenIssuersSecurity.For(ServiceNames.Saml)] = (["fed", "enterprise", "saml"], [AssertionStageSecurity.First]),
        [TokenIssuersSecurity.For(ServiceNames.Kerberos)] = (["kerberos"], [AssertionStageSecurity.First]),
        [TokenIssuersSecurity.For(ServiceNames.Totp)] = (["otp"], [AssertionStageSecurity.Second]),
        [TokenIssuersSecurity.For(ServiceNames.Passkey)] = (["hwk", "mfa"], [AssertionStageSecurity.Second, AssertionStageSecurity.Complete]),
        // One-time codes, links and push: e-mail code or magic link as a first factor (passwordless, amr "email" [+ "otp"]);
        // e-mail or SMS code ("otp" + "email"/"sms") or push approval ("swk" + "push") as a second factor. Never Complete.
        [TokenIssuersSecurity.For(ServiceNames.Otp)] = (["otp", "email", "sms", "swk", "push"], [AssertionStageSecurity.First, AssertionStageSecurity.Second]),
        // Biometrics are something-you-are: a first factor (primary 1:1 or identify-only 1:N) or a second factor, never a
        // complete sign-in on their own (NIST SP 800-63B §5.2.3 requires them to be bound to another authenticator).
        // Each modality service signs in with its own modality only: bio-face cannot assert a fingerprint.
        [TokenIssuersSecurity.For(ServiceNames.BioFace)] = (["bio", "face"], Biometric),
        [TokenIssuersSecurity.For(ServiceNames.BioFingerprint)] = (["bio", "fpt"], Biometric),
        [TokenIssuersSecurity.For(ServiceNames.BioIris)] = (["bio", "iris"], Biometric),
        [TokenIssuersSecurity.For(ServiceNames.BioRetina)] = (["bio", "retina"], Biometric),
        [TokenIssuersSecurity.For(ServiceNames.BioPalmPrint)] = (["bio"], Biometric),
        [TokenIssuersSecurity.For(ServiceNames.BioFingerVein)] = (["bio"], Biometric),
        [TokenIssuersSecurity.For(ServiceNames.BioPalmVein)] = (["bio"], Biometric),
        [TokenIssuersSecurity.For(ServiceNames.BioHandGeometry)] = (["bio"], Biometric),
        [TokenIssuersSecurity.For(ServiceNames.BioEar)] = (["bio"], Biometric),
        [TokenIssuersSecurity.For(ServiceNames.BioGait)] = (["bio"], Biometric),
    };

    /// <summary>
    /// Narrower amr for a first factor than the service may assert overall: the otp service signs users in only with an
    /// e-mail code or link (SMS and push are possession checks of a known user, never a way in).
    /// </summary>
    private static readonly Dictionary<string, HashSet<string>> FirstFactorAmr = new(StringComparer.Ordinal)
    {
        [TokenIssuersSecurity.For(ServiceNames.Otp)] = ["otp", "email"],
    };

    public static IReadOnlyCollection<string> TrustedIssuers => Map.Keys;

    public static bool IsAllowed(FactorAssertionSecurity assertion) =>
        Map.TryGetValue(assertion.Issuer, out var rule)
        && rule.Stages.Contains(assertion.Stage)
        && assertion.Amr.Count > 0
        && assertion.Amr.All(rule.Amr.Contains)
        && (assertion.Stage != AssertionStageSecurity.First || !FirstFactorAmr.TryGetValue(assertion.Issuer, out var first)
            || assertion.Amr.All(first.Contains) && assertion.Amr.Contains("email"));
}
