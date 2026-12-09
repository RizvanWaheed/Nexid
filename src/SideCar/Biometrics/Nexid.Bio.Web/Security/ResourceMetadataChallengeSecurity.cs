using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;

namespace Nexid.Bio.Security;

/// <summary>
/// RFC 9728 §5.1 for the biometric API: a 401 names the API's protected-resource metadata
/// (<c>/.well-known/oauth-protected-resource/v1/biometrics</c>), and RFC 8707 tokens bound to <c>&lt;origin&gt;/v1/biometrics</c>
/// are accepted beside the historical audience.
/// </summary>
public static class ResourceMetadataChallengeSecurity
{
    public const string Path = "/v1/biometrics";

    public static string Identifier(string origin) => origin.TrimEnd('/') + Path;

    public static string MetadataUrl(string origin) => origin.TrimEnd('/') + "/.well-known/oauth-protected-resource" + Path;

    public static string Header(string metadataUrl, string? error, string? description)
    {
        var header = $"Bearer resource_metadata=\"{metadataUrl}\"";
        if (!string.IsNullOrEmpty(error)) header += $", error=\"{error}\"";
        if (!string.IsNullOrEmpty(description)) header += $", error_description=\"{description.Replace("\"", "'")}\"";
        return header;
    }

    public static Task Write(JwtBearerChallengeContext context, string origin)
    {
        context.HandleResponse();
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.Headers.WWWAuthenticate = Header(MetadataUrl(origin), context.Error, context.ErrorDescription);
        return Task.CompletedTask;
    }
}
