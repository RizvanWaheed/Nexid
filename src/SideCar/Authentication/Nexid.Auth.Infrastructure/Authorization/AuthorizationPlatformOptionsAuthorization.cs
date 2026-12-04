namespace Nexid.Auth.Authorization;

/// <summary>
/// <c>Nexid:Authorization</c>: how Nexid services call the authorization services (src/Services/Authz.*): the token endpoint for the
/// entitlements delivered with a token, the tenant service for the access profile edited in the console.
/// </summary>
public sealed class AuthorizationPlatformOptionsAuthorization
{
    public const string Section = "Nexid:Authorization";

    /// <summary>False disconnects Nexid from the authorization services: no authz_* claims in tokens, no access profile in the console.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Decision service base URL. Default: Aspire's <c>services:authz-decision:http:0</c>, then <c>http://authz-decision:8080</c>.</summary>
    public string? DecisionAddress { get; set; }

    /// <summary>
    /// The authorization services' internal signing key (the same value as their <c>Authz:Internal:SigningKey</c>, which
    /// is also read when this is empty). Outside Development, without a key the bridge is off (identity-only deployments).
    /// </summary>
    public string? SigningKey { get; set; }

    /// <summary>Budget for the call while a token is being issued (default 1500 ms); on timeout the token is issued without entitlements.</summary>
    public int TimeoutMilliseconds { get; set; } = 1500;

    /// <summary>The authorization services' own development key, so both sides agree when nothing is configured locally.</summary>
    internal const string DevelopmentKey = "nexid-authz-development-only-signing-key-0123456789";
}
