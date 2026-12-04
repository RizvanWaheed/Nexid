namespace Nexid.Auth.Contracts;

/// <summary>Server-side password check for protocols without a browser (RADIUS, LDAP simple bind).</summary>
public sealed record CredentialCheckRequestContracts(string Login, string Password);
