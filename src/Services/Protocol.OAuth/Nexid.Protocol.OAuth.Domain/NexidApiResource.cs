namespace Nexid.Protocol.OAuth.Domain;

/// <summary>
/// Nexid's own APIs as API resources (RFC 8707 / RFC 9728), identified by URL prefixes of the public origin so MCP
/// clients can match them to the URLs they call. Their services accept these identifiers as audiences beside the
/// historical <c>nexid-authz</c> / <c>nexid-biometrics</c>, so clients that do not use resource indicators keep working.
/// </summary>
public sealed record NexidApiResource(string Path, string Name, string Description, IReadOnlyList<string> Scopes)
{
    /// <summary>Authorization services (RBAC, groups, ABAC, ReBAC, decisions) under <c>/v1</c>.</summary>
    public static readonly NexidApiResource Authorization = new("/v1", "Nexid Authorization API",
        "Roles, groups, policies, relationships and access decisions.", ["authz.check", "authz.read", "authz.admin"]);

    /// <summary>The AuthZEN access evaluation API under <c>/access/v1</c>.</summary>
    public static readonly NexidApiResource AuthZen = new("/access/v1", "Nexid AuthZEN API",
        "Access evaluations (OpenID AuthZEN).", ["authz.check"]);

    /// <summary>The biometric API under <c>/v1/biometrics</c>.</summary>
    public static readonly NexidApiResource Biometrics = new("/v1/biometrics", "Nexid Biometrics API",
        "Biometric subjects, enrollment, verification (1:1) and identification (1:N).",
        ["biometrics.read", "biometrics.enroll", "biometrics.verify", "biometrics.identify", "biometrics.admin"]);

    public static readonly IReadOnlyList<NexidApiResource> All = [Authorization, AuthZen, Biometrics];

    /// <summary>The identifier on an installation: the public origin followed by the path.</summary>
    public string IdentifierAt(string publicOrigin) => publicOrigin.TrimEnd('/') + Path;
}
