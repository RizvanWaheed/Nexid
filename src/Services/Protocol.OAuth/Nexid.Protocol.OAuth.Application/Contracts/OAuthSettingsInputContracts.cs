namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <param name="AuthorizationScopes">
/// Scopes of the authorization services this client may request (<c>authz.check</c>, <c>authz.read</c>,
/// <c>authz.admin</c>); tokens granted them carry the audience <c>nexid-authz</c>. Null or empty: none.
/// </param>
public sealed record OAuthSettingsInputContracts(List<string> RedirectUris, List<string> PostLogoutRedirectUris, bool AllowRefreshTokens, bool AllowDeviceFlow,
    List<string>? AuthorizationScopes = null);
