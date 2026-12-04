namespace Nexid.Authz.Security;

/// <summary>
/// <c>Authz:Authentication</c>: how callers authenticate. Production callers present Nexid access tokens
/// (administrators, or applications with client credentials) for the audience <see cref="Audience"/>.
/// </summary>
public sealed class AuthzAuthenticationOptionsSecurity
{
    public const string Section = "Authz:Authentication";

    /// <summary>Nexid issuer, e.g. <c>https://id.example.com</c> (OpenID configuration is read from it).</summary>
    public string? Authority { get; set; }

    /// <summary>Audience the Nexid tokens must carry (register the Authz API in Nexid with this identifier).</summary>
    public string Audience { get; set; } = "nexid-authz";

    /// <summary>
    /// Inside Nexid's container network: where to fetch the issuer's discovery document and keys when the public
    /// <see cref="Authority"/> (e.g. <c>http://localhost:8080</c>) is not reachable from the container, e.g.
    /// <c>http://gateway:8080</c>. Requests to the authority's host are sent there; tokens are still validated against the
    /// public issuer.
    /// </summary>
    public string? BackchannelAddress { get; set; }

    /// <summary>Allow http:// authorities (local development only).</summary>
    public bool RequireHttpsMetadata { get; set; } = true;

    /// <summary>
    /// Development only (ignored, with an error logged, in other environments): requests without an Authorization header
    /// are accepted as an administrator of the tenant named in <c>X-Authz-Tenant</c>. Lets you try the API without Nexid.
    /// </summary>
    public bool DevelopmentMode { get; set; }
}
