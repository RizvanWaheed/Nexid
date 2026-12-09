using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Nexid.AspNetCore.ResourceServer;

/// <summary>
/// The API's RFC 9728 document: Nexid's hosted copy when <see cref="NexidResourceServerOptions.Organisation"/> is set
/// (cached), otherwise built from the options. A hosted copy whose <c>resource</c> is not this API's identifier is
/// rejected (RFC 9728 §3.3).
/// </summary>
public sealed class ProtectedResourceMetadata(IOptions<NexidResourceServerOptions> options, IHttpClientFactory http, IMemoryCache cache,
    ILogger<ProtectedResourceMetadata> logger)
{
    public const string HttpClientName = "nexid-resource-metadata";

    public async Task<JsonObject> GetAsync(CancellationToken ct)
    {
        var o = options.Value;
        if (o.Organisation is not { Length: > 0 } organisation) return Local(o);
        return await cache.GetOrCreateAsync("nexid:prm", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = o.MetadataCacheDuration;
            try
            {
                var url = $"{o.Authority.TrimEnd('/')}/api/oauth/protected-resources/{Uri.EscapeDataString(organisation)}?resource={Uri.EscapeDataString(o.Resource)}";
                var hosted = await http.CreateClient(HttpClientName).GetFromJsonAsync<JsonObject>(url, ct);
                if (hosted?["resource"]?.GetValue<string>() is { } resource && ResourceIdentifier.Normalize(resource) == ResourceIdentifier.Normalize(o.Resource))
                {
                    hosted["resource"] = o.Resource;
                    return hosted;
                }
                logger.LogWarning("Nexid's metadata for {Resource} is missing or names another resource; using the local settings", o.Resource);
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException or InvalidOperationException)
            {
                logger.LogWarning(ex, "Nexid's metadata for {Resource} could not be fetched; using the local settings", o.Resource);
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30);
            }
            return Local(o);
        }) ?? Local(o);
    }

    /// <summary>The document from the options (RFC 9728 §2).</summary>
    public static JsonObject Local(NexidResourceServerOptions o)
    {
        var issuer = o.Authority.TrimEnd('/') + "/";
        var document = new JsonObject
        {
            ["resource"] = o.Resource,
            ["authorization_servers"] = new JsonArray(issuer),
            ["scopes_supported"] = new JsonArray(o.Scopes.Select(s => (JsonNode)JsonValue.Create(s)!).ToArray()),
            ["bearer_methods_supported"] = new JsonArray("header"),
        };
        if (!string.IsNullOrEmpty(o.ResourceName)) document["resource_name"] = o.ResourceName;
        if (!string.IsNullOrEmpty(o.DocumentationUrl)) document["resource_documentation"] = o.DocumentationUrl;
        if (!string.IsNullOrEmpty(o.PolicyUrl)) document["resource_policy_uri"] = o.PolicyUrl;
        if (!string.IsNullOrEmpty(o.TermsUrl)) document["resource_tos_uri"] = o.TermsUrl;
        return document;
    }
}
