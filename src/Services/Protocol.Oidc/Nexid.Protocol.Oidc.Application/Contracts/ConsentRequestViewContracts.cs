namespace Nexid.Protocol.Oidc.Application.Contracts;

/// <summary>
/// What the consent screen shows: the application, the scopes it asks for, those the user already allowed, and the APIs
/// (RFC 8707 resources) it asks to reach.
/// </summary>
public sealed record ConsentRequestViewContracts(string ClientId, string Application, string? LogoUrl, string? PrivacyPolicyUrl, string? TermsUrl,
    IReadOnlyList<ConsentScopeViewContracts> Scopes, IReadOnlyList<string> AlreadyGranted, IReadOnlyList<ConsentResourceViewContracts>? Resources = null);
