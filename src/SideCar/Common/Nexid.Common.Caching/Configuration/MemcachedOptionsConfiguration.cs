namespace Nexid.Common.Caching.Configuration;

/// <summary>Memcached settings (<c>Cache:Memcached</c>).</summary>
public sealed class MemcachedOptionsConfiguration
{
    /// <summary>
    /// The single endpoint is a configuration (discovery) endpoint: ElastiCache for Memcached and Memorystore for Memcached
    /// list their nodes there (<c>config get cluster</c>). Default true for those kinds, false for self-hosted Memcached.
    /// </summary>
    public bool? AutoDiscovery { get; set; }

    /// <summary>How often the node list is read again from the discovery endpoint.</summary>
    public int DiscoveryIntervalSeconds { get; set; } = 60;

    /// <summary>Open connections kept per node.</summary>
    public int MaxConnectionsPerNode { get; set; } = 16;
}
