namespace Nexid.Auth.Federation.Application.Services;

public sealed record ProviderEndpointsServices(string Authorization, string Token, string? UserInfo, string DefaultScopes, string? Issuer, bool FormPost);
