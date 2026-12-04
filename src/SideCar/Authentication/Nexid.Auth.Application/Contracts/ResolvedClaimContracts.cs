namespace Nexid.Auth.Contracts;

/// <summary>A released claim/attribute. <see cref="IdToken"/> and <see cref="AccessToken"/> are destinations for OIDC/OAuth;
/// assertion protocols (SAML, WS-Federation) release every claim marked <see cref="IdToken"/>.</summary>
public sealed record ResolvedClaimContracts(string Type, IReadOnlyList<string> Values, bool IdToken, bool AccessToken);
