namespace Nexid.Common.Caching.Configuration;

/// <summary>What a cache kind speaks and allows: protocol, default port and TLS, and the sign-in methods it accepts.</summary>
public sealed record CacheProfileConfiguration(
    CacheKindConfiguration Kind,
    string DisplayName,
    CacheEngineConfiguration Engine,
    int DefaultPort,
    bool TlsByDefault,
    bool TlsSupported,
    bool DatabasesSupported,
    IReadOnlyList<CacheAuthenticationConfiguration> Authentication)
{
    private static readonly CacheAuthenticationConfiguration[] NoneOrPassword =
        [CacheAuthenticationConfiguration.None, CacheAuthenticationConfiguration.Password];

    private static readonly CacheAuthenticationConfiguration[] Aws =
        [CacheAuthenticationConfiguration.None, CacheAuthenticationConfiguration.Password, CacheAuthenticationConfiguration.AwsIam];

    private static readonly CacheAuthenticationConfiguration[] Entra =
        [CacheAuthenticationConfiguration.Password, CacheAuthenticationConfiguration.EntraId];

    private static readonly CacheAuthenticationConfiguration[] GoogleIam =
        [CacheAuthenticationConfiguration.None, CacheAuthenticationConfiguration.GoogleIam];

    private static readonly CacheAuthenticationConfiguration[] Open = [CacheAuthenticationConfiguration.None];

    private static readonly Dictionary<CacheKindConfiguration, CacheProfileConfiguration> Profiles = new CacheProfileConfiguration[]
    {
        new(CacheKindConfiguration.Memory, "In-process", CacheEngineConfiguration.Memory, 0, false, false, false, Open),
        new(CacheKindConfiguration.Redis, "Redis OSS / Valkey (self-hosted)", CacheEngineConfiguration.Redis, 6379, false, true, true, NoneOrPassword),
        new(CacheKindConfiguration.Memcached, "Memcached (self-hosted)", CacheEngineConfiguration.Memcached, 11211, false, true, false, Open),
        // ElastiCache: in-transit encryption is required by serverless caches and recommended for node-based ones.
        new(CacheKindConfiguration.AwsElastiCacheValkey, "Amazon ElastiCache for Valkey", CacheEngineConfiguration.Redis, 6379, true, true, false, Aws),
        new(CacheKindConfiguration.AwsElastiCacheRedisOss, "Amazon ElastiCache for Redis OSS", CacheEngineConfiguration.Redis, 6379, true, true, false, Aws),
        new(CacheKindConfiguration.AwsElastiCacheMemcached, "Amazon ElastiCache for Memcached", CacheEngineConfiguration.Memcached, 11211, true, true, false, Open),
        // Azure: TLS only (the non-TLS ports are disabled by default); access keys or Microsoft Entra ID.
        new(CacheKindConfiguration.AzureManagedRedis, "Azure Managed Redis", CacheEngineConfiguration.Redis, 10000, true, true, false, Entra),
        new(CacheKindConfiguration.AzureCacheForRedis, "Azure Cache for Redis", CacheEngineConfiguration.Redis, 6380, true, true, true, Entra),
        new(CacheKindConfiguration.AzureCacheForRedisEnterprise, "Azure Cache for Redis Enterprise", CacheEngineConfiguration.Redis, 10000, true, true, false, [CacheAuthenticationConfiguration.Password]),
        // Memorystore: in-transit encryption is optional and uses the instance's server CA (Cache:CaCertificatePath).
        new(CacheKindConfiguration.GoogleMemorystoreValkey, "Memorystore for Valkey", CacheEngineConfiguration.Redis, 6379, false, true, false, GoogleIam),
        new(CacheKindConfiguration.GoogleMemorystoreRedis, "Memorystore for Redis", CacheEngineConfiguration.Redis, 6379, false, true, true, NoneOrPassword),
        new(CacheKindConfiguration.GoogleMemorystoreRedisCluster, "Memorystore for Redis Cluster", CacheEngineConfiguration.Redis, 6379, false, true, false, GoogleIam),
        new(CacheKindConfiguration.GoogleMemorystoreMemcached, "Memorystore for Memcached", CacheEngineConfiguration.Memcached, 11211, false, false, false, Open),
        // OCI Cache: TLS always on; optional ACL users with passwords.
        new(CacheKindConfiguration.OracleCacheValkey, "OCI Cache (Valkey)", CacheEngineConfiguration.Redis, 6379, true, true, false, NoneOrPassword),
        new(CacheKindConfiguration.OracleCacheRedis, "OCI Cache (Redis)", CacheEngineConfiguration.Redis, 6379, true, true, false, NoneOrPassword),
    }.ToDictionary(p => p.Kind);

    public static CacheProfileConfiguration For(CacheKindConfiguration kind) =>
        Profiles.TryGetValue(kind, out var profile) ? profile : throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown cache kind.");

    public static IReadOnlyCollection<CacheProfileConfiguration> All => Profiles.Values;

    /// <summary>True for kinds whose single endpoint lists the Memcached nodes (<c>config get cluster</c>).</summary>
    public bool HasMemcachedDiscovery => Kind is CacheKindConfiguration.AwsElastiCacheMemcached or CacheKindConfiguration.GoogleMemorystoreMemcached;
}
