using Nexid.Common.Caching.Configuration;

namespace Nexid.Authz.Client;

/// <summary>Configuration section <c>NexidAuthz</c>.</summary>
public sealed class AuthzClientOptions
{
    public const string Section = "NexidAuthz";

    /// <summary>Gateway or decision service URL, e.g. <c>https://authz.example.com</c>.</summary>
    public Uri? BaseAddress { get; set; }

    /// <summary>Token endpoint of Nexid for the client-credentials grant (scope <c>authz.check</c>).</summary>
    public Uri? TokenEndpoint { get; set; }

    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }
    public string Scope { get; set; } = "authz.check";

    /// <summary>Per-attempt timeout (default 2 s).</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(2);

    /// <summary>
    /// Local cache of Permit/Deny answers per identical request (default 0 = off). Keep it short: it delays revocation.
    /// </summary>
    public TimeSpan DecisionCacheDuration { get; set; } = TimeSpan.Zero;

    /// <summary>
    /// The authorization platform's shared cache, for tenants whose access profile delivers entitlements by cache
    /// (<c>authz_mode=cache</c>): the same settings as the platform's <c>Cache</c> section (<c>NexidAuthz:Cache:Kind</c>,
    /// <c>Endpoints</c>, <c>Authentication</c> …) — Redis OSS, Valkey or Memcached, on AWS, Azure, Google Cloud, OCI or
    /// self-hosted. Without it (and without <see cref="Redis"/>) those entitlements are fetched from the entitlements API.
    /// </summary>
    public CacheOptionsConfiguration Cache { get; set; } = new();

    /// <summary>Shorthand for a self-hosted Redis: a StackExchange.Redis connection string (used when <see cref="Cache"/> is not set).</summary>
    public string? Redis { get; set; }

    /// <summary>Key prefix of the platform's cache entries (default <c>nexid-authz:</c>).</summary>
    public string RedisInstanceName { get; set; } = "nexid-authz:";

    /// <summary>The cache settings in force: <see cref="Cache"/>, or <see cref="Redis"/> as a self-hosted Redis, or none.</summary>
    public CacheOptionsConfiguration? EffectiveCache =>
        Cache.Kind != CacheKindConfiguration.Memory ? Cache
        : Redis is { Length: > 0 } redis ? new CacheOptionsConfiguration { Kind = CacheKindConfiguration.Redis, Configuration = redis }
        : null;
}
