namespace Nexid.Protocol.Saml.Application.Contracts;

/// <summary>Our own metadata: IdP (SSO/SLO) or SP (ACS/SLO); published certificates include keys still in rollover.</summary>
public sealed record SamlMetadataModelContracts(string EntityId, bool IdentityProvider, string? SingleSignOnUrl, string? AcsUrl, string SingleLogoutUrl,
    IReadOnlyList<string> Certificates, IReadOnlyList<string> NameIdFormats, DateTimeOffset ValidUntil);
