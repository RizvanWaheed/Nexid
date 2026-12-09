namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <param name="AuthorizationScopes">
/// Scopes of the authorization services this client may request (<c>authz.check</c>, <c>authz.read</c>,
/// <c>authz.admin</c>); tokens granted them carry the audience <c>nexid-authz</c>. Null or empty: none.
/// </param>
/// <param name="Resources">
/// API resources (RFC 8707 identifiers) the client may request tokens for with <c>resource=</c>. Null: unchanged.
/// </param>
/// <param name="TokenExchange">RFC 8693: allow this client to exchange tokens (confidential clients only). Null: unchanged.</param>
/// <param name="TokenExchangeMode"><c>delegation</c> (records the caller in <c>act</c>) or <c>impersonation</c>. Null: unchanged.</param>
/// <param name="ServedResources">API resources this client serves: tokens issued for them are the ones it may exchange. Null: unchanged.</param>
public sealed record OAuthSettingsInputContracts(List<string> RedirectUris, List<string> PostLogoutRedirectUris, bool AllowRefreshTokens, bool AllowDeviceFlow,
    List<string>? AuthorizationScopes = null, List<string>? Resources = null, bool? TokenExchange = null, string? TokenExchangeMode = null,
    List<string>? ServedResources = null, bool? Ciba = null, string? CibaDeliveryMode = null, string? CibaNotificationEndpoint = null,
    bool? CibaUserCode = null);
