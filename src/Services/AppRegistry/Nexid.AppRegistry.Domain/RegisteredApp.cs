using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.AppRegistry.Domain;

/// <summary>
/// An application of a tenant, independent of the protocol it speaks. Protocol details (OIDC redirect URIs, SAML ACS, WS-Fed
/// realm, RADIUS shared secret…) live in the protocol service identified by <see cref="Protocol"/> and <see cref="ProtocolKey"/>.
/// </summary>
public sealed class RegisteredApp : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public required string DisplayName { get; set; }
    public string? Description { get; set; }
    public string? LogoUrl { get; set; }
    public AppProtocolDomain Protocol { get; set; } = AppProtocolDomain.Oidc;
    /// <summary>client_id, SAML entity id, WS-Fed realm, RADIUS client name or LDAP service DN — set by the protocol service.</summary>
    public string? ProtocolKey { get; set; }
    public Guid? OwnerUserId { get; set; }

    public MfaPolicyModeDomain MfaPolicy { get; set; } = MfaPolicyModeDomain.Optional;
    public List<Guid> MfaGroupIds { get; set; } = [];
    public LoginMethodsDomain AllowedLoginMethods { get; set; } = LoginMethodsDomain.All;
    /// <summary>When true, only users holding at least one role of this app may sign in.</summary>
    public bool RequireAssignment { get; set; }
    /// <summary>
    /// A third-party application: users are asked to approve the scopes it requests (OpenID Connect consent screen) and can
    /// revoke the grant later. First-party applications (false, the default) are treated as already approved.
    /// </summary>
    public bool RequireConsent { get; set; }
    /// <summary>Privacy policy and terms of the application, linked on the consent screen.</summary>
    public string? PrivacyPolicyUrl { get; set; }
    public string? TermsUrl { get; set; }
    public List<ClaimMapping> ClaimMappings { get; set; } = [];

    public bool IsReferenceApp { get; set; }

    /// <summary>Who created it: <c>admin</c>; <c>dynamic</c> (the client registered itself, RFC 7591); <c>cimd</c> (client ID metadata document).</summary>
    public string Source { get; set; } = AppSources.Admin;
    public bool Enabled { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>MFA is required by policy, by group membership or because the client asked for it.</summary>
    public bool RequiresMfa(IEnumerable<Guid> userGroupIds, bool requestedByClient) =>
        requestedByClient || MfaPolicy switch
        {
            MfaPolicyModeDomain.Required => true,
            MfaPolicyModeDomain.RequiredForGroups when MfaGroupIds.Count > 0 => userGroupIds.Any(MfaGroupIds.Contains),
            _ => false,
        };

    /// <summary>The app is usable for sign-in only once its protocol registration exists.</summary>
    public bool IsReady => Enabled && !string.IsNullOrEmpty(ProtocolKey);
}
