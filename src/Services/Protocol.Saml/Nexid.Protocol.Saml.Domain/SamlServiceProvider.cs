using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.Saml.Domain;

/// <summary>A relying party of the Nexid SAML IdP (one per App Registry application with protocol SAML).</summary>
public sealed class SamlServiceProvider : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid ApplicationId { get; set; }
    public required string EntityId { get; set; }
    public List<AcsEndpoint> AssertionConsumerServices { get; set; } = [];
    public string? SingleLogoutUrl { get; set; }
    public SamlBindingType SingleLogoutBinding { get; set; } = SamlBindingType.Redirect;
    /// <summary>PEM certificates that may sign AuthnRequests and LogoutRequests/Responses (several during rollover).</summary>
    public List<string> SigningCertificates { get; set; } = [];
    public string? EncryptionCertificate { get; set; }
    public bool RequireSignedRequests { get; set; } = true;
    public bool SignResponse { get; set; } = true;
    public bool SignAssertion { get; set; } = true;
    public bool EncryptAssertion { get; set; }
    public NameIdFormat NameIdFormat { get; set; } = NameIdFormat.EmailAddress;
    /// <summary>Claim used as NameID value for Unspecified/EmailAddress (default email; sub for Persistent).</summary>
    public string NameIdClaim { get; set; } = "email";
    public AttributeProfile AttributeProfile { get; set; } = AttributeProfile.Basic;
    public int AssertionLifetimeMinutes { get; set; } = 5;
    public bool AllowIdpInitiated { get; set; }
    public string? DefaultRelayState { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Selects the ACS for an AuthnRequest. Only registered URLs are ever used (the URL in the request is a selector, never a
    /// destination). Responses are always sent with HTTP-POST.
    /// </summary>
    public AcsEndpoint ResolveAcs(string? requestedUrl, int? requestedIndex)
    {
        AcsEndpoint? acs;
        if (requestedUrl is not null)
            acs = AssertionConsumerServices.FirstOrDefault(a => string.Equals(a.Url, requestedUrl, StringComparison.Ordinal))
                  ?? throw new SamlProtocolException(SamlStatusCodes.Requester, "The AssertionConsumerServiceURL is not registered for this service provider.");
        else if (requestedIndex is int index)
            acs = AssertionConsumerServices.FirstOrDefault(a => a.Index == index)
                  ?? throw new SamlProtocolException(SamlStatusCodes.Requester, "The AssertionConsumerServiceIndex is not registered.");
        else
            acs = AssertionConsumerServices.FirstOrDefault(a => a.IsDefault) ?? AssertionConsumerServices.OrderBy(a => a.Index).FirstOrDefault()
                  ?? throw new SamlProtocolException(SamlStatusCodes.Responder, "The service provider has no AssertionConsumerService.");
        if (acs.Binding != SamlBindingType.Post)
            throw new SamlProtocolException(SamlStatusCodes.Requester, "Only the HTTP-POST binding is supported for assertion delivery.");
        return acs;
    }

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(EntityId) || EntityId.Length > 1024) throw new DomainValidationExceptionDomain("Entity id is required (max 1024 characters).");
        if (AssertionConsumerServices.Count == 0) throw new DomainValidationExceptionDomain("At least one AssertionConsumerService is required.");
        if (AssertionConsumerServices.GroupBy(a => a.Index).Any(g => g.Count() > 1)) throw new DomainValidationExceptionDomain("ACS indexes must be unique.");
        foreach (var acs in AssertionConsumerServices) SecureUrl(acs.Url, "AssertionConsumerService");
        if (SingleLogoutUrl is not null) SecureUrl(SingleLogoutUrl, "SingleLogoutService");
        if (RequireSignedRequests && SigningCertificates.Count == 0)
            throw new DomainValidationExceptionDomain("Signed requests are required but no SP signing certificate is configured.");
        if (EncryptAssertion && string.IsNullOrEmpty(EncryptionCertificate)) throw new DomainValidationExceptionDomain("Assertion encryption needs an SP encryption certificate.");
        if (!SignResponse && !SignAssertion) throw new DomainValidationExceptionDomain("Sign the response, the assertion, or both.");
        if (AssertionLifetimeMinutes is < 1 or > 60) throw new DomainValidationExceptionDomain("Assertion lifetime must be 1–60 minutes.");
        if (NameIdFormat == NameIdFormat.Persistent) NameIdClaim = "sub";
    }

    public static void SecureUrl(string url, string what)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("https" or "http") || uri.Scheme == "http" && !uri.IsLoopback)
            throw new DomainValidationExceptionDomain($"{what} '{url}' must be an absolute HTTPS URL.");
    }
}
