using Nexid.Auth.SharedKernel;

namespace Nexid.AppRegistry.Domain;

public static class LoginMethodPolicy
{
    /// <summary>Maps the session's primary authentication method (RFC 8176 amr) to the per-app allow-list.</summary>
    public static bool IsAllowed(IReadOnlyCollection<string> amr, LoginMethodsDomain allowed)
    {
        var primary =
            amr.Contains("kerberos") ? LoginMethodsDomain.Kerberos :
            amr.Contains("enterprise") || amr.Contains("saml") ? LoginMethodsDomain.Federation :
            amr.Contains("social") ? LoginMethodsDomain.Social :
            amr.Contains("ldap") ? LoginMethodsDomain.Ldap :
            amr.Contains("pwd") ? LoginMethodsDomain.Password :
            amr.Contains("hwk") ? LoginMethodsDomain.Passkey :
            // Last: a biometric is the primary method only when nothing else was (password + face MFA is a password sign-in).
            amr.Contains("bio") ? LoginMethodsDomain.Biometric :
            LoginMethodsDomain.None;
        return primary != LoginMethodsDomain.None && (allowed & primary) != 0;
    }

    public static bool RequestsMfa(string? acrValues) =>
        (acrValues ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Any(v => v is "mfa" or "urn:nexid:mfa" or "http://schemas.openid.net/pape/policies/2007/06/multi-factor"
                  or "urn:oasis:names:tc:SAML:2.0:ac:classes:MobileTwoFactorContract" or "http://schemas.microsoft.com/claims/multipleauthn");
}
