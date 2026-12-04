using Nexid.Auth.SharedKernel;

namespace Nexid.AppRegistry.Domain;

/// <summary>Configurable claim (OIDC/OAuth) or attribute (SAML/WS-Federation/RADIUS) released for an application.</summary>
public sealed class ClaimMapping
{
    public required string ClaimType { get; set; }
    public ClaimSourceDomain Source { get; set; } = ClaimSourceDomain.UserAttribute;
    /// <summary>Attribute name for UserAttribute, literal for Static; ignored for GroupNames/AppRoles.</summary>
    public string? Value { get; set; }
    /// <summary>Only release when this scope was granted (null = always).</summary>
    public string? RequiredScope { get; set; }
    public bool IncludeInIdToken { get; set; } = true;
    public bool IncludeInAccessToken { get; set; } = true;
}
