namespace Nexid.Protocol.Oidc.Application.Contracts;

/// <param name="DisplayName">From the scope registry; null for standard OpenID Connect scopes (the page describes those).</param>
public sealed record ConsentScopeViewContracts(string Name, string? DisplayName, string? Description);
