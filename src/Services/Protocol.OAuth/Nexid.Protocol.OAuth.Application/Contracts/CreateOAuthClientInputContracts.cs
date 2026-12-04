using Nexid.Auth.SharedKernel;

namespace Nexid.Protocol.OAuth.Application.Contracts;

public sealed record CreateOAuthClientInputContracts(ApplicationKindDomain Kind, List<string> RedirectUris, List<string> PostLogoutRedirectUris, bool AllowRefreshTokens,
    bool AllowDeviceFlow, List<string>? AuthorizationScopes = null);
