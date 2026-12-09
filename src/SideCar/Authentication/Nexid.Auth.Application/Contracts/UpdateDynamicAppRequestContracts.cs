namespace Nexid.Auth.Contracts;

/// <summary>What a self-registered client may change about its application (RFC 7592 update, or a refreshed metadata document).</summary>
public sealed record UpdateDynamicAppRequestContracts(string DisplayName, string? LogoUrl, string? PrivacyPolicyUrl, string? TermsUrl);
