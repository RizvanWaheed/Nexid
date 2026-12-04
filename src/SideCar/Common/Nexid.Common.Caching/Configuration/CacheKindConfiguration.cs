namespace Nexid.Common.Caching.Configuration;

/// <summary>Where the shared cache runs (configuration key <c>Cache:Kind</c>). Each kind fixes the protocol and its defaults.</summary>
public enum CacheKindConfiguration
{
    /// <summary>In-process cache of each replica: only for single-replica deployments and development.</summary>
    Memory = 0,

    /// <summary>Self-hosted Redis OSS or Valkey (standalone, Sentinel or cluster).</summary>
    Redis,

    /// <summary>Self-hosted Memcached.</summary>
    Memcached,

    /// <summary>Amazon ElastiCache for Valkey (node-based or serverless).</summary>
    AwsElastiCacheValkey,

    /// <summary>Amazon ElastiCache for Redis OSS (node-based or serverless).</summary>
    AwsElastiCacheRedisOss,

    /// <summary>Amazon ElastiCache for Memcached.</summary>
    AwsElastiCacheMemcached,

    /// <summary>Azure Managed Redis (OSS or Enterprise cluster policy).</summary>
    AzureManagedRedis,

    /// <summary>Azure Cache for Redis, Basic, Standard and Premium tiers (Premium clustering included).</summary>
    AzureCacheForRedis,

    /// <summary>Azure Cache for Redis Enterprise and Enterprise Flash tiers.</summary>
    AzureCacheForRedisEnterprise,

    /// <summary>Google Cloud Memorystore for Valkey.</summary>
    GoogleMemorystoreValkey,

    /// <summary>Google Cloud Memorystore for Redis (Basic or Standard tier instance).</summary>
    GoogleMemorystoreRedis,

    /// <summary>Google Cloud Memorystore for Redis Cluster.</summary>
    GoogleMemorystoreRedisCluster,

    /// <summary>Google Cloud Memorystore for Memcached.</summary>
    GoogleMemorystoreMemcached,

    /// <summary>OCI Cache (Oracle Cloud Infrastructure) with the Valkey engine.</summary>
    OracleCacheValkey,

    /// <summary>OCI Cache (Oracle Cloud Infrastructure) with the Redis engine.</summary>
    OracleCacheRedis,
}
