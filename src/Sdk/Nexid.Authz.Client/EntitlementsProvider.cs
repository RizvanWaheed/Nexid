using System.Globalization;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nexid.Authz.Client.AspNetCore;
using Nexid.Common.Caching.Hosting;

namespace Nexid.Authz.Client;

/// <summary>The caller's entitlements, wherever the tenant's access profile delivers them.</summary>
public interface IEntitlementsProvider
{
    /// <summary>Never throws for availability problems: returns <see cref="EntitlementsModel.None"/> (every check false) instead.</summary>
    Task<EntitlementsModel> GetAsync(ClaimsPrincipal user, CancellationToken ct = default);
}

/// <summary>
/// Reads <c>authz_mode</c> from the token:
/// <list type="bullet">
/// <item><c>token</c>: the <c>authz_*</c> claims (no network call);</item>
/// <item><c>cache</c>: the Redis entry named by <c>authz_ctx</c>, if Redis is configured and the entry is not older than
/// the models' current revisions; otherwise the API;</item>
/// <item><c>api</c> or no claim: <c>GET /v1/decision/entitlements/{subject}</c> with the client's own token.</item>
/// </list>
/// The result is memoised for the current HTTP request.
/// </summary>
public sealed class EntitlementsProvider : IEntitlementsProvider
{
    public const string ItemKey = "nexid.authz.entitlements";

    private readonly HttpClient _http;
    private readonly IHttpContextAccessor _context;
    private readonly ILogger<EntitlementsProvider> _logger;
    private readonly IDistributedCache? _cache;

    public EntitlementsProvider(HttpClient http, EntitlementsCache cache, IHttpContextAccessor context, ILogger<EntitlementsProvider> logger)
    {
        _http = http;
        _context = context;
        _logger = logger;
        _cache = cache.Cache;
    }

    public async Task<EntitlementsModel> GetAsync(ClaimsPrincipal user, CancellationToken ct = default)
    {
        var http = _context.HttpContext;
        if (http is not null && ReferenceEquals(http.User, user) && http.Items[ItemKey] is EntitlementsModel memo) return memo;
        var subject = AccessSubjectsAspNetCore.From(user) is { } s ? $"{s.Type}:{s.Id}" : null;
        if (subject is null) return EntitlementsModel.None("anonymous");

        var result = user.FindFirst("authz_mode")?.Value switch
        {
            "token" => FromClaims(subject, user),
            "cache" => await FromCacheAsync(user, ct) ?? await FromApiAsync(subject, ct),
            _ => await FromApiAsync(subject, ct),
        };
        if (http is not null && ReferenceEquals(http.User, user)) http.Items[ItemKey] = result;
        return result;
    }

    /// <summary>Arrays arrive as repeated claims (or one JSON array claim, depending on the token handler).</summary>
    public static EntitlementsModel FromClaims(string subject, ClaimsPrincipal user)
    {
        IReadOnlyList<string> List(string type) => user.FindAll(type).SelectMany(c =>
            c.Value.StartsWith('[') ? JsonSerializer.Deserialize<List<string>>(c.Value) ?? [] : [c.Value]).Distinct(StringComparer.Ordinal).ToList();

        var attributes = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        if (user.FindFirst("authz_attributes")?.Value is { Length: > 0 } json)
            foreach (var p in JsonDocument.Parse(json).RootElement.EnumerateObject()) attributes[p.Name] = p.Value.Clone();
        var revisions = user.FindFirst("authz_rev")?.Value is { Length: > 0 } rev
            ? JsonSerializer.Deserialize<Dictionary<string, long>>(rev) ?? []
            : [];
        return new EntitlementsModel(subject, List("authz_roles"), List("authz_groups"), List("authz_permissions"), List("authz_denied"), attributes, revisions)
        {
            Source = EntitlementSourceModel.Token,
        };
    }

    private async Task<EntitlementsModel?> FromCacheAsync(ClaimsPrincipal user, CancellationToken ct)
    {
        if (_cache is null || user.FindFirst("authz_ctx")?.Value is not { Length: > 0 } key) return null;
        try
        {
            var bytes = await _cache.GetAsync(key, ct);
            if (bytes is null) return null;
            var entry = JsonSerializer.Deserialize<EntitlementsModel>(bytes, AuthzClient.Json);
            if (entry is null) return null;
            // ent:{tenant}:{subject} → rev:{tenant}:{model}
            var tenant = key.Split(':')[1];
            foreach (var (model, at) in entry.Revisions)
                if (long.TryParse(await _cache.GetStringAsync($"rev:{tenant}:{model}", ct), NumberStyles.Integer, CultureInfo.InvariantCulture, out var now) && now > at)
                    return null; // stale: a model changed since; ask the API (which recomputes and refreshes the entry)
            return entry with { Source = EntitlementSourceModel.Cache };
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Entitlements cache unavailable; using the API");
            return null;
        }
    }

    private async Task<EntitlementsModel> FromApiAsync(string subject, CancellationToken ct)
    {
        try
        {
            var result = await _http.GetFromJsonAsync<EntitlementsModel>($"v1/decision/entitlements/{Uri.EscapeDataString(subject)}", AuthzClient.Json, ct);
            return result is null ? EntitlementsModel.None(subject) : result with { Source = EntitlementSourceModel.Api };
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Entitlements API unavailable for {Subject}; nothing is granted", subject);
            return EntitlementsModel.None(subject);
        }
    }

}

/// <summary>
/// One connection per application to the platform's shared cache (Redis OSS, Valkey or Memcached, as configured in
/// <c>NexidAuthz:Cache</c>), for the entitlement entries; none when not configured.
/// </summary>
public sealed class EntitlementsCache : IAsyncDisposable
{
    private readonly DistributedCacheFactoryHosting _factory = new();

    public EntitlementsCache(IOptions<AuthzClientOptions> options, ILoggerFactory loggers)
    {
        if (options.Value.EffectiveCache is { } cache)
            Cache = _factory.Create(cache, options.Value.RedisInstanceName, loggers);
    }

    public IDistributedCache? Cache { get; }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();
}
