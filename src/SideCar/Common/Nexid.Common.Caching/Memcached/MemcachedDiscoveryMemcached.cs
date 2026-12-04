using System.Globalization;
using Nexid.Common.Caching.Configuration;

namespace Nexid.Common.Caching.Memcached;

/// <summary>
/// Node discovery through a configuration endpoint (ElastiCache for Memcached, Memorystore for Memcached):
/// <c>config get cluster</c> answers <c>CONFIG cluster 0 n</c>, a version line, and <c>host|ip|port</c> entries.
/// </summary>
public static class MemcachedDiscoveryMemcached
{
    public static async Task<(long Version, IReadOnlyList<EndpointConfiguration> Nodes)> DiscoverAsync(
        string host, int port, MemcachedTlsMemcached? tls, CancellationToken ct)
    {
        await using var connection = await MemcachedConnectionMemcached.OpenAsync(host, port, tls, ct).ConfigureAwait(false);
        await connection.WriteAsync("config get cluster", ReadOnlyMemory<byte>.Empty, ct).ConfigureAwait(false);
        var header = await connection.ReadLineAsync(ct).ConfigureAwait(false);
        if (!header.StartsWith("CONFIG cluster ", StringComparison.Ordinal))
            throw new InvalidOperationException($"{host}:{port} is not a Memcached configuration endpoint ('{header}'). Set Cache:Memcached:AutoDiscovery=false to use it as a node.");
        var length = int.Parse(header.Split(' ')[^1], CultureInfo.InvariantCulture);
        var block = System.Text.Encoding.ASCII.GetString(await connection.ReadBlockAsync(length, ct).ConfigureAwait(false));
        var end = await connection.ReadLineAsync(ct).ConfigureAwait(false);
        if (end != "END") throw new InvalidOperationException("Malformed Memcached configuration response.");

        var lines = block.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var version = long.Parse(lines[0], CultureInfo.InvariantCulture);
        var nodes = new List<EndpointConfiguration>();
        foreach (var entry in lines.Skip(1).SelectMany(l => l.Split(' ', StringSplitOptions.RemoveEmptyEntries)))
        {
            var parts = entry.Split('|');
            if (parts.Length != 3) continue;
            // The IP without TLS (no name lookup per node); the host name with TLS, which the certificate names.
            var address = tls is null && parts[1].Length > 0 ? parts[1] : parts[0];
            nodes.Add(new EndpointConfiguration(address, int.Parse(parts[2], CultureInfo.InvariantCulture)));
        }
        return (version, nodes);
    }
}
