namespace Nexid.Protocol.Oidc.Application.Contracts;

/// <summary>What the consent screen shows: the application, the scopes it asks for and those the user already allowed.</summary>
public sealed record ConsentRequestViewContracts(string ClientId, string Application, string? LogoUrl, string? PrivacyPolicyUrl, string? TermsUrl,
    IReadOnlyList<ConsentScopeViewContracts> Scopes, IReadOnlyList<string> AlreadyGranted);
