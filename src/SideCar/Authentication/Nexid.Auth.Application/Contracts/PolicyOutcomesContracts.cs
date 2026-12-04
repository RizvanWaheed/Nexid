namespace Nexid.Auth.Contracts;

public static class PolicyOutcomesContracts
{
    public const string Allow = "allow";
    /// <summary>Sign in again (no session, disallowed login method for this app).</summary>
    public const string LoginRequired = "login_required";
    /// <summary>Step up to multi-factor authentication.</summary>
    public const string MfaRequired = "mfa_required";
    public const string Denied = "denied";
}
