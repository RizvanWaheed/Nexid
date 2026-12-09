using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Api.Endpoints;

/// <summary>
/// RFC 7591/7592 wire details: the bearer token (initial access token or registration access token), the caller's address
/// for rate limiting, and answers that are never cached (they can carry a registration access token).
/// </summary>
internal static class RegistrationResponseSupportPublic
{
    internal static string? Bearer(HttpContext http)
    {
        var header = http.Request.Headers.Authorization.ToString();
        return header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header["Bearer ".Length..].Trim() : null;
    }

    internal static string? ClientIp(HttpContext http) => http.Connection.RemoteIpAddress?.ToString();

    internal static IResult Respond(HttpContext http, RegistrationResultContracts result)
    {
        http.Response.Headers.CacheControl = "no-store";
        http.Response.Headers.Pragma = "no-cache";
        if (result.WwwAuthenticate is { } challenge) http.Response.Headers.WWWAuthenticate = challenge;
        return result.Body is null ? Results.StatusCode(result.Status) : Results.Json(result.Body, statusCode: result.Status);
    }
}
