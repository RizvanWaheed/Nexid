namespace Nexid.Protocol.OAuth.Api.Endpoints;

/// <summary>
/// How RFC 9728 documents are served: JSON, cacheable for five minutes, and readable from any origin (browser-based MCP
/// clients fetch them cross-origin; they are public by design). Unknown resources are 404.
/// </summary>
internal static class ResourceMetadataSupportPublic
{
    internal static IResult Respond(HttpContext http, IReadOnlyDictionary<string, object>? document)
    {
        http.Response.Headers.AccessControlAllowOrigin = "*";
        if (document is null) return Results.NotFound();
        http.Response.Headers.CacheControl = "public, max-age=300";
        return Results.Json(document);
    }
}
