using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Auth.Hosting;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Api.Adapters;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Api.Endpoints;

/// <summary>Nexid as SAML 2.0 identity provider: metadata, SSO (Redirect/POST, SP- and IdP-initiated) and Single Logout.</summary>
internal static class SamlIdentityProviderEndpointSupportPublic
{
    internal static string LoginUrl(TenantInfoTenancy t, string returnUrl, SsoOutcomeContracts outcome)
    {
        var resumeUrl = outcome.ApplicationId is Guid appId ? $"{returnUrl}{(returnUrl.Contains('?') ? '&' : '?')}nexid_app={appId}" : returnUrl;
        var page = outcome.Kind == SsoOutcomeKindContracts.Mfa ? "/login/mfa" : "/login";
        var url = $"{page}?tenant={Uri.EscapeDataString(t.Slug)}&returnUrl={Uri.EscapeDataString(resumeUrl)}";
        return outcome.Kind == SsoOutcomeKindContracts.ForcedLogin ? url + "&force=1" : url;
    }

    internal static void ExpireSessionCookie(HttpContext http, NexidOptions options) =>
        http.Response.Cookies.Delete(options.SessionCookieName, new CookieOptions { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Lax, Path = "/" });
}
