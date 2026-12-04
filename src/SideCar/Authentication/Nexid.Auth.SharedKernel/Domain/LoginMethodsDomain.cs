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
    All = Password | Passkey | Social | Ldap | Federation | Kerberos,
}
