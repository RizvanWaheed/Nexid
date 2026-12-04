namespace Nexid.Auth.Security;

/// <summary>
/// Which authentication-method service may assert which RFC 8176 "amr" values and stages. The Session service
/// rejects any assertion outside this map, so a defect in one factor service cannot mint another factor.
/// </summary>
public static class AssertionPolicySecurity
{
    private static readonly Dictionary<string, (HashSet<string> Amr, HashSet<AssertionStageSecurity> Stages)> Map = new(StringComparer.Ordinal)
    {
        [TokenIssuersSecurity.For(ServiceNames.Password)] = (["pwd"], [AssertionStageSecurity.First]),
        [TokenIssuersSecurity.For(ServiceNames.Ldap)] = (["pwd", "ldap"], [AssertionStageSecurity.First]),
        [TokenIssuersSecurity.For(ServiceNames.Federation)] = (["fed", "social", "enterprise"], [AssertionStageSecurity.First]),
        [TokenIssuersSecurity.For(ServiceNames.Saml)] = (["fed", "enterprise", "saml"], [AssertionStageSecurity.First]),
        [TokenIssuersSecurity.For(ServiceNames.Kerberos)] = (["kerberos"], [AssertionStageSecurity.First]),
        [TokenIssuersSecurity.For(ServiceNames.Totp)] = (["otp"], [AssertionStageSecurity.Second]),
        [TokenIssuersSecurity.For(ServiceNames.Passkey)] = (["hwk", "mfa"], [AssertionStageSecurity.Second, AssertionStageSecurity.Complete]),
    };

    public static IReadOnlyCollection<string> TrustedIssuers => Map.Keys;

    public static bool IsAllowed(FactorAssertionSecurity assertion) =>
        Map.TryGetValue(assertion.Issuer, out var rule)
        && rule.Stages.Contains(assertion.Stage)
        && assertion.Amr.Count > 0
        && assertion.Amr.All(rule.Amr.Contains);
}
