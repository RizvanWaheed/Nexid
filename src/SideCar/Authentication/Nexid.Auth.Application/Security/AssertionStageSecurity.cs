namespace Nexid.Auth.Security;

public enum AssertionStageSecurity
{
    /// <summary>First factor (password, LDAP, federation). MFA may still be required.</summary>
    First = 0,
    /// <summary>Second factor bound to a pending sign-in.</summary>
    Second = 1,
    /// <summary>Self-sufficient multi-factor credential (user-verified passkey).</summary>
    Complete = 2,
}
