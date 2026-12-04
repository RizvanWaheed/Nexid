namespace Nexid.Protocol.Oidc.Domain;

public enum AuthorizeVerdict
{
    /// <summary>Issue an authorization code.</summary>
    Issue,
    /// <summary>Send the browser to the hosted login.</summary>
    Login,
    /// <summary>Send the browser to the hosted login and force re-authentication (prompt=login, max_age, method not allowed).</summary>
    ForcedLogin,
    /// <summary>Send the browser to the MFA step.</summary>
    Mfa,
    /// <summary>Return an OAuth/OIDC error to the client.</summary>
    Deny,
}
