using System.Globalization;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Nexid.Common.Caching.Configuration;

namespace Nexid.Common.Caching.Memcached;

/// <summary>
/// <see cref="IDistributedCache"/> on Memcached (text protocol): consistent hashing over the nodes, connection pools, TLS,
/// and node discovery for ElastiCache and Memorystore. Values are stored as they are (no envelope), under
/// <c>{instanceName}{key}</c>. Sliding expiration is kept in the item flags and renewed with <c>touch</c>; an absolute
/// expiration caps the first lifetime only (Memcached has no per-item deadline to enforce it on later renewals).
/// </summary>
public sealed class MemcachedDistributedCacheMemcached : IDistributedCache, IAsyncDisposable
{
    private const int MaxRelativeSeconds = 60 * 60 * 24 * 30; // beyond 30 days Memcached reads the number as a Unix time

    private readonly CacheOptionsConfiguration _options;
    private readonly string _instanceName;
    private readonly MemcachedTlsMemcached? _tls;
    private readonly ILogger _logger;
    private readonly TimeProvider _time;
    private readonly CancellationTokenSource _stop = new();
    private readonly SemaphoreSlim _init = new(1, 1);
    private volatile MemcachedHashRingMemcached? _ring;
    private long _version = -1;
    private Task? _discovery;

    public MemcachedDistributedCacheMemcached(CacheOptionsConfiguration options, string instanceName, ILogger logger, TimeProvider time)
    {
        _options = options;
        _instanceName = instanceName;
        _logger = logger;
        _time = time;
        if (options.EffectiveTls)
        {
            var ca = options.CaCertificatePath is { Length: > 0 } path
                ? System.Security.Cryptography.X509Certificates.X509CertificateLoader.LoadCertificateFromFile(path)
                : null;
            _tls = new MemcachedTlsMemcached(options.TlsServerName, ca);
        }
    }

    private bool AutoDiscovery => _options.Memcached.AutoDiscovery ?? CacheProfileConfiguration.For(_options.Kind).HasMemcachedDiscovery;

    public byte[]? Get(string key) => GetAsync(key).GetAwaiter().GetResult();

    public async Task<byte[]?> GetAsync(string key, CancellationToken token = default)
    {
        var item = MemcachedKeyMemcached.For(_instanceName + key);
        var (value, flags) = await RunAsync<(byte[]? Data, uint Flags)>(item, async (c, ct) =>
        {
            await c.WriteAsync($"get {item}", ReadOnlyMemory<byte>.Empty, ct).ConfigureAwait(false);
            var line = await c.ReadLineAsync(ct).ConfigureAwait(false);
            if (line == "END") return (null, 0u);
            var parts = Expect(line, "VALUE").Split(' ');
            var data = await c.ReadBlockAsync(int.Parse(parts[3], CultureInfo.InvariantCulture), ct).ConfigureAwait(false);
            Expect(await c.ReadLineAsync(ct).ConfigureAwait(false), "END");
            return (data, uint.Parse(parts[2], CultureInfo.InvariantCulture));
        }, token).ConfigureAwait(false);
        if (value is not null && flags > 0) await TouchAsync(item, (int)flags, token).ConfigureAwait(false);
        return value;
    }

    public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => SetAsync(key, value, options).GetAwaiter().GetResult();

    public async Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(value);
        var item = MemcachedKeyMemcached.For(_instanceName + key);
        var (lifetime, sliding) = Lifetime(options);
        var reply = await RunAsync(item, async (c, ct) =>
        {
            await c.WriteAsync($"set {item} {sliding} {lifetime} {value.Length}", value, ct).ConfigureAwait(false);
            return await c.ReadLineAsync(ct).ConfigureAwait(false);
        }, token).ConfigureAwait(false);
        Expect(reply, "STORED");
    }

    public void Refresh(string key) => RefreshAsync(key).GetAwaiter().GetResult();

    /// <summary>Renews a sliding entry: reads its flags (the sliding seconds) and touches it.</summary>
    public async Task RefreshAsync(string key, CancellationToken token = default) => await GetAsync(key, token).ConfigureAwait(false);

    public void Remove(string key) => RemoveAsync(key).GetAwaiter().GetResult();

    public async Task RemoveAsync(string key, CancellationToken token = default)
    {
        var item = MemcachedKeyMemcached.For(_instanceName + key);
        var reply = await RunAsync(item, async (c, ct) =>
        {
            await c.WriteAsync($"delete {item}", ReadOnlyMemory<byte>.Empty, ct).ConfigureAwait(false);
            return await c.ReadLineAsync(ct).ConfigureAwait(false);
        }, token).ConfigureAwait(false);
        if (reply is not ("DELETED" or "NOT_FOUND")) Expect(reply, "DELETED");
    }

    private async Task TouchAsync(string item, int seconds, CancellationToken token)
    {
        try
        {
            await RunAsync(item, async (c, ct) =>
            {
                await c.WriteAsync($"touch {item} {seconds}", ReadOnlyMemory<byte>.Empty, ct).ConfigureAwait(false);
                return await c.ReadLineAsync(ct).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            _logger.LogDebug(ex, "Sliding renewal of a Memcached entry failed");
        }
    }

    /// <summary>Expiration in Memcached terms: seconds up to 30 days, a Unix time beyond; the sliding seconds go in the flags.</summary>
    private (long Lifetime, uint Sliding) Lifetime(DistributedCacheEntryOptions options)
    {
        var now = _time.GetUtcNow();
        TimeSpan? ttl = options.AbsoluteExpirationRelativeToNow;
        if (options.AbsoluteExpiration is { } at) ttl = ttl is { } t ? TimeSpan.FromTicks(Math.Min(t.Ticks, (at - now).Ticks)) : at - now;
        uint sliding = 0;
        if (options.SlidingExpiration is { } s)
        {
            sliding = (uint)Math.Clamp(Math.Ceiling(s.TotalSeconds), 1, MaxRelativeSeconds);
            ttl = ttl is { } t ? TimeSpan.FromTicks(Math.Min(t.Ticks, s.Ticks)) : s;
        }
        if (ttl is null) return (0, sliding);                          // no expiry
        var seconds = (long)Math.Ceiling(ttl.Value.TotalSeconds);
        if (seconds <= 0) seconds = 1;                                   // already due: shortest lifetime, not "never expires"
        return (seconds <= MaxRelativeSeconds ? seconds : now.ToUnixTimeSeconds() + seconds, sliding);
    }

    private static string Expect(string line, string expected)
    {
        if (line.StartsWith(expected, StringComparison.Ordinal)) return line;
        throw new InvalidOperationException(line.StartsWith("SERVER_ERROR", StringComparison.Ordinal) || line.StartsWith("CLIENT_ERROR", StringComparison.Ordinal) || line == "ERROR"
            ? $"Memcached refused the command: {line}"
            : $"Unexpected Memcached reply '{line}' (expected {expected}).");
    }

    private async Task<T> RunAsync<T>(string item, Func<MemcachedConnectionMemcached, CancellationToken, Task<T>> operation, CancellationToken token)
    {
        var ring = _ring ?? await StartAsync(token).ConfigureAwait(false);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(_options.OperationTimeoutMilliseconds);
        return await ring.For(item).RunAsync(operation, timeout.Token).ConfigureAwait(false);
    }

    /// <summary>Builds the node ring on first use (from the endpoints or the discovery endpoint) and starts rediscovery.</summary>
    private async Task<MemcachedHashRingMemcached> StartAsync(CancellationToken ct)
    {
        await _init.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (_ring is { } ready) return ready;
            var profile = CacheProfileConfiguration.For(_options.Kind);
            var endpoints = _options.Endpoints.Select(e => EndpointConfiguration.TryParse(e, profile.DefaultPort, out var p) ? p : throw new InvalidOperationException($"Bad endpoint {e}")).ToList();
            if (AutoDiscovery)
            {
                await DiscoverAsync(endpoints[0], ct).ConfigureAwait(false);
                _discovery = RediscoverAsync(endpoints[0], _stop.Token);
            }
            else _ring = Ring(endpoints);
            return _ring!;
        }
        finally
        {
            _init.Release();
        }
    }

    private async Task DiscoverAsync(EndpointConfiguration endpoint, CancellationToken ct)
    {
        var (version, nodes) = await MemcachedDiscoveryMemcached.DiscoverAsync(endpoint.Host, endpoint.Port, _tls, ct).ConfigureAwait(false);
        if (version == Interlocked.Read(ref _version) || nodes.Count == 0) return;
        var old = _ring;
        _ring = Ring(nodes);
        Interlocked.Exchange(ref _version, version);
        _logger.LogInformation("Memcached nodes (configuration version {Version}): {Nodes}", version, string.Join(", ", nodes));
        if (old is not null)
            foreach (var node in old.Nodes) _ = node.DisposeAsync().AsTask(); // idle connections only; in-flight ones finish
    }

    private async Task RediscoverAsync(EndpointConfiguration endpoint, CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(_options.Memcached.DiscoveryIntervalSeconds));
        try
        {
            while (await timer.WaitForNextTickAsync(ct).ConfigureAwait(false))
            {
                try { await DiscoverAsync(endpoint, ct).ConfigureAwait(false); }
                catch (Exception ex) when (!ct.IsCancellationRequested) { _logger.LogWarning(ex, "Memcached node discovery failed; keeping the current nodes"); }
            }
        }
        catch (OperationCanceledException) { }
    }

    private MemcachedHashRingMemcached Ring(IEnumerable<EndpointConfiguration> endpoints) =>
        new(endpoints.Select(e => new MemcachedNodeMemcached(e.Host, e.Port, _tls, _options.Memcached.MaxConnectionsPerNode,
            TimeSpan.FromMilliseconds(_options.ConnectTimeoutMilliseconds))).ToList());

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync().ConfigureAwait(false);
        if (_discovery is not null) await _discovery.ConfigureAwait(false);
        if (_ring is { } ring) foreach (var node in ring.Nodes) await node.DisposeAsync().ConfigureAwait(false);
        _stop.Dispose();
        _init.Dispose();
    }
}
