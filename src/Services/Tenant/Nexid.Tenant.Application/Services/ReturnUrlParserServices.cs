using System.Web;
using Nexid.Auth.SharedKernel;

namespace Nexid.Tenant.Application.Services;

public static class ReturnUrlParserServices
{
    /// <summary>Parameter protocol services add to their resume URLs so the login page can show the application.</summary>
    public const string AppParameter = "nexid_app";

    public static ReturnUrlAppServices? Parse(string? returnUrl)
    {
        if (string.IsNullOrEmpty(returnUrl) || !returnUrl.StartsWith('/')) return null;
        var q = returnUrl.IndexOf('?');
        if (q < 0) return null;
        var query = HttpUtility.ParseQueryString(returnUrl[(q + 1)..]);
        if (Guid.TryParse(query[AppParameter], out var appId)) return new ReturnUrlAppServices(null, null, appId);
        if (returnUrl.StartsWith("/connect/authorize", StringComparison.OrdinalIgnoreCase) && query["client_id"] is { Length: > 0 } clientId)
            return new ReturnUrlAppServices(AppProtocolDomain.Oidc, clientId, null);
        return null;
    }

    /// <summary>client_id of a pending /connect/authorize request.</summary>
    public static string? ExtractClientId(string? returnUrl) => Parse(returnUrl) is { Protocol: AppProtocolDomain.Oidc } r ? r.ProtocolKey : null;
}
