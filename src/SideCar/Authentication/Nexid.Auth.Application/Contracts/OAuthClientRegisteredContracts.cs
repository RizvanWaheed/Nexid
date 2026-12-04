namespace Nexid.Auth.Contracts;

/// <summary>The secret is returned once; the OAuth service stores only its hash.</summary>
public sealed record OAuthClientRegisteredContracts(string ClientId, string? ClientSecret);
