using Nexid.Auth.SharedKernel;

namespace Nexid.Protocol.OAuth.Application.Contracts;

public sealed record OAuthSettingsViewContracts(string ClientId, ApplicationKindDomain Kind, string ClientType, IReadOnlyList<string> RedirectUris,
    IReadOnlyList<string> PostLogoutRedirectUris, bool AllowRefreshTokens, bool AllowDeviceFlow, IReadOnlyList<string>? AuthorizationScopes = null,
    IReadOnlyList<string>? Resources = null, bool TokenExchange = false, string TokenExchangeMode = "delegation",
    IReadOnlyList<string>? ServedResources = null, bool Ciba = false, string CibaDeliveryMode = "poll", string? CibaNotificationEndpoint = null,
    bool CibaUserCode = false);
