using Nexid.Auth.SharedKernel;

namespace Nexid.Protocol.OAuth.Application.Contracts;

public sealed record OAuthSettingsViewContracts(string ClientId, ApplicationKindDomain Kind, string ClientType, IReadOnlyList<string> RedirectUris,
    IReadOnlyList<string> PostLogoutRedirectUris, bool AllowRefreshTokens, bool AllowDeviceFlow, IReadOnlyList<string>? AuthorizationScopes = null);
