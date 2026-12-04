namespace Nexid.Protocol.Saml.Domain;

/// <summary>Maps Nexid authentication methods (amr) to SAML AuthnContextClassRef and detects MFA requests.</summary>
public static class SamlAuthnContexts
{
    private const string C = "urn:oasis:names:tc:SAML:2.0:ac:classes:";
    public const string PasswordProtectedTransport = C + "PasswordProtectedTransport";
    public const string Kerberos = C + "Kerberos";
    public const string MobileTwoFactor = C + "MobileTwoFactorContract";
    public const string TimeSyncToken = C + "TimeSyncToken";
    public const string X509 = C + "X509";
    public const string Unspecified = C + "unspecified";
    public const string MicrosoftMultipleAuthn = "http://schemas.microsoft.com/claims/multipleauthn";
    public const string NexidMfa = "urn:nexid:mfa";

    private static readonly HashSet<string> MfaClasses = [MobileTwoFactor, TimeSyncToken, MicrosoftMultipleAuthn, NexidMfa,
        "https://refeds.org/profile/mfa", "http://schemas.openid.net/pape/policies/2007/06/multi-factor"];

    public static bool RequestsMfa(IEnumerable<string> classRefs) => classRefs.Any(MfaClasses.Contains);

    public static bool IsMfa(IReadOnlyCollection<string> amr) => amr.Contains("mfa");

    /// <summary>Class reference describing how the session was authenticated, preferring one the SP asked for.</summary>
    public static string For(IReadOnlyCollection<string> amr, IReadOnlyCollection<string> requested)
    {
        var mfa = IsMfa(amr);
        if (mfa && requested.FirstOrDefault(MfaClasses.Contains) is { } wanted) return wanted;
        if (mfa) return MobileTwoFactor;
        if (amr.Contains("kerberos")) return Kerberos;
        if (amr.Contains("hwk") || amr.Contains("swk")) return X509;
        if (amr.Contains("pwd")) return PasswordProtectedTransport;
        return Unspecified;
    }
}
