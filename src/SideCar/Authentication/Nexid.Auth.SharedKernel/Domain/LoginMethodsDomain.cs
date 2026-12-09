using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

[Flags]
[WireName("LoginMethods")]
public enum LoginMethodsDomain
{
    None = 0,
    Password = 1,
    Passkey = 2,
    Social = 4,
    Ldap = 8,
    Federation = 16,
    Kerberos = 32,
    /// <summary>Biometric sign-in (face, fingerprint, iris…) as a first factor, by login (1:1) or identify-only (1:N).</summary>
    Biometric = 64,
    /// <summary>Passwordless e-mail: a magic link or a one-time code sent to the user's confirmed address.</summary>
    EmailLink = 128,
    All = Password | Passkey | Social | Ldap | Federation | Kerberos | Biometric | EmailLink,
}
