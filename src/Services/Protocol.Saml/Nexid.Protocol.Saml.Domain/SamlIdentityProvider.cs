using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.Saml.Domain;

/// <summary>An upstream SAML IdP that users can sign in with (Nexid acts as service provider).</summary>
public sealed class SamlIdentityProvider : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public required string DisplayName { get; set; }
    public required string EntityId { get; set; }
    public required string SingleSignOnUrl { get; set; }
    public SamlBindingType SingleSignOnBinding { get; set; } = SamlBindingType.Redirect;
    public List<string> SigningCertificates { get; set; } = [];
    public bool SignAuthnRequests { get; set; } = true;
    /// <summary>When false, a signed Response covering an unsigned Assertion is also accepted.</summary>
    public bool RequireSignedAssertions { get; set; } = true;
    public NameIdFormat RequestedNameIdFormat { get; set; } = NameIdFormat.Unspecified;
    public SamlAttributeMap AttributeMap { get; set; } = SamlAttributeMap.CreateDefault();
    public bool AutoProvision { get; set; }
    public bool AutoLinkByEmail { get; set; }
    public Guid? DefaultGroupId { get; set; }
    public bool ShowOnLoginPage { get; set; } = true;
    public bool Enabled { get; set; } = true;
    public int ClockSkewSeconds { get; set; } = 120;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(DisplayName)) throw new DomainValidationExceptionDomain("Display name is required.");
        if (string.IsNullOrWhiteSpace(EntityId)) throw new DomainValidationExceptionDomain("Entity id is required.");
        SamlServiceProvider.SecureUrl(SingleSignOnUrl, "SingleSignOnService");
        if (SigningCertificates.Count == 0) throw new DomainValidationExceptionDomain("At least one IdP signing certificate is required.");
        if (ClockSkewSeconds is < 0 or > 600) throw new DomainValidationExceptionDomain("Clock skew must be 0–600 seconds.");
    }
}
