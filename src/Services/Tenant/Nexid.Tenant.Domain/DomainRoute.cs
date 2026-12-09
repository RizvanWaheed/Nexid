using Nexid.Common.SharedKernel;

namespace Nexid.Tenant.Domain;

/// <summary>
/// Home-realm discovery: users whose e-mail address is in <see cref="Domain"/> are sent straight to the organisation's
/// identity provider (an OpenID Connect provider of the federation service or a SAML identity provider). Ownership of the
/// domain is proven with a DNS TXT record before the route is used (unless the installation turns that off).
/// </summary>
public sealed class DomainRoute : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    /// <summary>Lower-case, ASCII (IDN as punycode) domain, e.g. <c>contoso.com</c>.</summary>
    public required string Domain { get; set; }
    /// <summary>Addresses in subdomains (<c>eu.contoso.com</c>) are routed too.</summary>
    public bool IncludeSubdomains { get; set; }
    /// <summary><c>oidc</c> or <c>saml</c>.</summary>
    public required string ProviderKind { get; set; }
    public Guid ProviderId { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    /// <summary>Users of this domain may only sign in through the identity provider (no password or e-mail link).</summary>
    public bool ForceSso { get; set; }
    public required string VerificationToken { get; set; }
    public DateTimeOffset? VerifiedAt { get; set; }
    public DateTimeOffset? LastCheckedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public bool IsActive(bool requireVerification) => !requireVerification || VerifiedAt is not null;

    /// <summary>Where the browser starts the sign-in with the identity provider.</summary>
    public string StartPath => ProviderKind == "saml" ? $"/api/auth/saml/{ProviderId}" : $"/api/auth/external/{ProviderId}";

    public bool Matches(string emailDomain) =>
        emailDomain == Domain || (IncludeSubdomains && emailDomain.EndsWith("." + Domain, StringComparison.Ordinal));
}
