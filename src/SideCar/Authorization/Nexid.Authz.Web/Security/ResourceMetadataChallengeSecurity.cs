using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;

namespace Nexid.Authz.Security;

/// <summary>
/// RFC 9728 §5.1: a 401 from the API names its protected-resource metadata, so a client (an MCP client, an agent) that
/// knows only the API's URL can find the authorization server and the scopes to ask for.
/// </summary>
public static class ResourceMetadataChallengeSecurity
{
    /// <summary>The resource identifiers (RFC 8707) of the authorization APIs on an origin: <c>/v1</c> and AuthZEN's <c>/access/v1</c>.</summary>
    public static string[] ResourceIdentifiers(string origin) => [origin.TrimEnd('/') + "/v1", origin.TrimEnd('/') + "/access/v1"];

    /// <summary>The metadata URL for a request path: AuthZEN under <c>/access</c>, everything else under <c>/v1</c>.</summary>
    public static string MetadataUrl(string origin, PathString path) =>
        origin.TrimEnd('/') + "/.well-known/oauth-protected-resource" + (path.StartsWithSegments("/access") ? "/access/v1" : "/v1");

    /// <summary><c>Bearer resource_metadata="…"</c>, followed by the error the handler determined, if any.</summary>
    public static string Header(string metadataUrl, string? error, string? description)
    {
        var header = $"Bearer resource_metadata=\"{metadataUrl}\"";
        if (!string.IsNullOrEmpty(error)) header += $", error=\"{error}\"";
        if (!string.IsNullOrEmpty(description)) header += $", error_description=\"{description.Replace("\"", "'")}\"";
        return header;
    }

    /// <summary>Answers the challenge itself: 401 with the metadata pointer and the bearer error.</summary>
    public static Task Write(JwtBearerChallengeContext context, string origin)
    {
        context.HandleResponse();
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.Headers.WWWAuthenticate = Header(MetadataUrl(origin, context.Request.Path), context.Error, context.ErrorDescription);
        return Task.CompletedTask;
    }
}
