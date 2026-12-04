using System.Collections.Concurrent;
using System.Globalization;

namespace Nexid.Common.Caching.Memcached;

/// <summary>A Memcached node with a bounded pool of connections. A connection that fails is discarded, never reused.</summary>
public sealed class MemcachedNodeMemcached(string host, int port, MemcachedTlsMemcached? tls, int maxConnections, TimeSpan connectTimeout)
    : IAsyncDisposable
{
    private readonly ConcurrentBag<MemcachedConnectionMemcached> _idle = [];
    private readonly SemaphoreSlim _slots = new(maxConnections, maxConnections);
    private volatile bool _retired;

    public string Name { get; } = $"{host}:{port.ToString(CultureInfo.InvariantCulture)}";

    public async Task<T> RunAsync<T>(Func<MemcachedConnectionMemcached, CancellationToken, Task<T>> operation, CancellationToken ct)
    {
        await _slots.WaitAsync(ct).ConfigureAwait(false);
        MemcachedConnectionMemcached? connection = null;
        try
        {
            if (!_idle.TryTake(out connection))
            {
                using var connect = CancellationTokenSource.CreateLinkedTokenSource(ct);
                connect.CancelAfter(connectTimeout);
                connection = await MemcachedConnectionMemcached.OpenAsync(host, port, tls, connect.Token).ConfigureAwait(false);
            }
            var result = await operation(connection, ct).ConfigureAwait(false);
            if (!_retired)
            {
                _idle.Add(connection);
                connection = null;
            }
            return result;
        }
        finally
        {
            // Failed mid-operation (protocol state unknown) or the node left the ring: close instead of pooling.
            if (connection is not null) await connection.DisposeAsync().ConfigureAwait(false);
            _slots.Release();
        }
    }

    /// <summary>Closes the idle connections; operations still running close theirs when they finish.</summary>
    public async ValueTask DisposeAsync()
    {
        _retired = true;
        while (_idle.TryTake(out var connection)) await connection.DisposeAsync().ConfigureAwait(false);
    }
}
