using System.Text;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Api.Endpoints;

/// <summary>
/// CIBA wire details: the request is <c>application/x-www-form-urlencoded</c> with the client's credentials in an HTTP
/// Basic header (client_secret_basic) or in the form (client_secret_post); answers are never cached.
/// </summary>
internal static class BackchannelRequestSupportPublic
{
    internal static async Task<(CibaAuthenticationRequestContracts Request, bool Basic)> ReadAsync(HttpContext http, CancellationToken ct)
    {
        var form = http.Request.HasFormContentType ? await http.Request.ReadFormAsync(ct) : FormCollection.Empty;
        string? clientId = form["client_id"], secret = form["client_secret"];
        var basic = false;
        var header = http.Request.Headers.Authorization.ToString();
        if (header.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase))
        {
            basic = true;
            try
            {
                var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(header["Basic ".Length..].Trim()));
                var colon = decoded.IndexOf(':');
                if (colon > 0)
                {
                    // RFC 6749 §2.3.1: both parts are form-urlencoded.
                    clientId = Uri.UnescapeDataString(decoded[..colon].Replace('+', ' '));
                    secret = Uri.UnescapeDataString(decoded[(colon + 1)..].Replace('+', ' '));
                }
            }
            catch (FormatException)
            {
                clientId = secret = null;
            }
        }
        string? Value(string name) => form[name] is { Count: > 0 } v ? v[0] : null;
        return (new CibaAuthenticationRequestContracts(clientId, secret, Value("scope"), Value("client_notification_token"), Value("acr_values"),
            Value("login_hint_token"), Value("id_token_hint"), Value("login_hint"), Value("binding_message"), Value("user_code"), Value("requested_expiry"),
            Value("request"), form["resource"].Where(r => !string.IsNullOrEmpty(r)).Select(r => r!).ToList()), basic);
    }

    internal static IResult Respond(HttpContext http, ProtocolResultContracts result)
    {
        http.Response.Headers.CacheControl = "no-store";
        http.Response.Headers.Pragma = "no-cache";
        if (result.WwwAuthenticate is { } challenge) http.Response.Headers.WWWAuthenticate = challenge;
        return result.Body is null ? Results.StatusCode(result.Status) : Results.Json(result.Body, statusCode: result.Status);
    }
}
