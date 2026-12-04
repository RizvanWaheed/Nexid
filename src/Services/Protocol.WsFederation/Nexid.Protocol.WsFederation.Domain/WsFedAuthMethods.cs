namespace Nexid.Protocol.WsFederation.Domain;

/// <summary>Nexid amr → SAML 1.1 AuthenticationMethod / SAML 2.0 AuthnContextClassRef as WS-Fed RPs (ADFS conventions) expect.</summary>
public static class WsFedAuthMethods
{
    public const string MultipleAuthn = "http://schemas.microsoft.com/claims/multipleauthn";

    public static bool RequestsMfa(string? wauth) => wauth is MultipleAuthn or "urn:nexid:mfa";

    public static string Saml11(IReadOnlyCollection<string> amr) =>
        amr.Contains("mfa") ? MultipleAuthn
        : amr.Contains("kerberos") ? "urn:ietf:rfc:1510"
        : amr.Contains("pwd") ? "urn:oasis:names:tc:SAML:1.0:am:password"
        : "urn:oasis:names:tc:SAML:1.0:am:unspecified";

    public static string Saml20(IReadOnlyCollection<string> amr) =>
        amr.Contains("mfa") ? MultipleAuthn
        : amr.Contains("kerberos") ? "urn:oasis:names:tc:SAML:2.0:ac:classes:Kerberos"
        : amr.Contains("pwd") ? "urn:oasis:names:tc:SAML:2.0:ac:classes:PasswordProtectedTransport"
        : "urn:oasis:names:tc:SAML:2.0:ac:classes:unspecified";
}
