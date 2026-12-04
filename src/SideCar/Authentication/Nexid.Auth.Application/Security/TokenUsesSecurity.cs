namespace Nexid.Auth.Security;

/// <summary>Kinds of internal token, carried in the "use" claim.</summary>
public static class TokenUsesSecurity
{
    /// <summary>Minted by the gateway for requests carrying a valid browser session.</summary>
    public const string User = "user";
    /// <summary>Minted by the gateway for anonymous browser requests (carries the resolved tenant).</summary>
    public const string Anonymous = "anon";
    /// <summary>Service-to-service call.</summary>
    public const string Service = "service";
    /// <summary>Proof that an authentication factor was verified (consumed by the Session service).</summary>
    public const string Factor = "factor";
    /// <summary>Session-issued handle for a sign-in that still needs a second factor.</summary>
    public const string Pending = "pending";
}
