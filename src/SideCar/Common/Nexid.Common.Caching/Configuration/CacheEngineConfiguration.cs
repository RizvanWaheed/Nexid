namespace Nexid.Common.Caching.Configuration;

/// <summary>The wire protocol behind a <see cref="CacheKindConfiguration"/>.</summary>
public enum CacheEngineConfiguration
{
    Memory = 0,

    /// <summary>RESP: Redis OSS, Valkey and Redis Enterprise, through StackExchange.Redis.</summary>
    Redis,

    /// <summary>Memcached text protocol.</summary>
    Memcached,
}
