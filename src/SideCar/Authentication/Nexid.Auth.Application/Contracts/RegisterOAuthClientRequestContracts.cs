using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Contracts;

/// <summary>Creates the OAuth 2.0 / OpenID Connect client registration of an application (OAuth service).</summary>
public sealed record RegisterOAuthClientRequestContracts(Guid ApplicationId, string TenantSlug, string DisplayName, ApplicationKindDomain Kind,
    IReadOnlyList<string> RedirectUris, IReadOnlyList<string> PostLogoutRedirectUris, bool AllowRefreshTokens, string? ClientId);
