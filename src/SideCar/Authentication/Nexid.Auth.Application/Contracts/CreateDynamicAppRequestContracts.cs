namespace Nexid.Auth.Contracts;

/// <summary>
/// The application behind a client that registered itself (RFC 7591) or is identified by a client metadata document:
/// third-party by nature, so consent is always required.
/// </summary>
/// <param name="Source"><c>dynamic</c> (RFC 7591) or <c>cimd</c> (client ID metadata document).</param>
public sealed record CreateDynamicAppRequestContracts(Guid TenantId, string DisplayName, string? LogoUrl, string? PrivacyPolicyUrl, string? TermsUrl, string Source);
