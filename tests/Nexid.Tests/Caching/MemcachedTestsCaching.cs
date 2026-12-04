using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging.Abstractions;
using Nexid.Common.Caching.Configuration;
using Nexid.Common.Caching.Memcached;

namespace Nexid.Tests.Caching;

public sealed class MemcachedTestsCaching
{
    [Fact]
    public void Keys_that_memcached_refuses_are_hashed_stably()
    {
        Assert.Equal("nexid-authz:ent:abc:user:1", MemcachedKeyMemcached.For("nexid-authz:ent:abc:user:1"));
        var spaced = MemcachedKeyMemcached.For("nexid-authz:ent:abc:client:my app");
        Assert.DoesNotContain(' ', spaced);
        Assert.Equal(spaced, MemcachedKeyMemcached.For("nexid-authz:ent:abc:client:my app"));
        Assert.True(MemcachedKeyMemcached.For(new string('k', 400)).Length <= MemcachedKeyMemcached.MaxLength);
    }

    [Fact]
    public async Task Ring_maps_a_key_to_the_same_node_every_time()
    {
        var nodes = Enumerable.Range(1, 3).Select(i => new MemcachedNodeMemcached($"10.0.0.{i}", 11211, null, 1, TimeSpan.FromSeconds(1))).ToList();
        var ring = new MemcachedHashRingMemcached(nodes);
        var again = new MemcachedHashRingMemcached(nodes);
        foreach (var key in Enumerable.Range(0, 200).Select(i => $"key-{i}"))
            Assert.Same(ring.For(key), again.For(key));
        Assert.Equal(3, Enumerable.Range(0, 300).Select(i => ring.For($"k{i}")).Distinct().Count());
        foreach (var node in nodes) await node.DisposeAsync();
    }

    [Fact]
    public async Task Distributed_cache_round_trips_through_the_text_protocol()
    {
        await using var server = FakeMemcached.Start();
        await using var cache = new MemcachedDistributedCacheMemcached(new CacheOptionsConfiguration
        {
            Kind = CacheKindConfiguration.Memcached,
            Endpoints = [$"127.0.0.1:{server.Port}"],
        }, "nexid-authz:", NullLogger.Instance, TimeProvider.System);

        await cache.SetStringAsync("rev:t1:rbac", "42", new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5) });
        Assert.Equal("42", await cache.GetStringAsync("rev:t1:rbac"));
        Assert.Equal(300, server.Expiry["nexid-authz:rev:t1:rbac"]);

        await cache.SetAsync("sliding", new byte[] { 1, 2, 3 }, new DistributedCacheEntryOptions { SlidingExpiration = TimeSpan.FromSeconds(90) });
        Assert.Equal(new byte[] { 1, 2, 3 }, await cache.GetAsync("sliding"));
        Assert.Contains("touch nexid-authz:sliding 90", server.Commands);

        await cache.RemoveAsync("rev:t1:rbac");
        Assert.Null(await cache.GetStringAsync("rev:t1:rbac"));
        await cache.RemoveAsync("missing");
    }

    [Fact]
    public async Task Nodes_come_from_the_configuration_endpoint()
    {
        await using var node = FakeMemcached.Start();
        await using var discovery = FakeMemcached.Start(cluster: $"7\nnode1|127.0.0.1|{node.Port}");
        await using var cache = new MemcachedDistributedCacheMemcached(new CacheOptionsConfiguration
        {
            Kind = CacheKindConfiguration.AwsElastiCacheMemcached,
            UseTls = false,
            Endpoints = [$"127.0.0.1:{discovery.Port}"],
        }, "", NullLogger.Instance, TimeProvider.System);

        await cache.SetStringAsync("k", "v");
        Assert.Contains("config get cluster", discovery.Commands);
        Assert.True(node.Expiry.ContainsKey("k"));
    }

    /// <summary>A minimal Memcached text-protocol server: get, set, delete, touch and config get cluster.</summary>
    private sealed class FakeMemcached : IAsyncDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource _stop = new();
        private readonly ConcurrentDictionary<string, (byte[] Data, uint Flags)> _items = new();
        private readonly string? _cluster;

        private FakeMemcached(string? cluster) => _cluster = cluster;

        public ConcurrentDictionary<string, long> Expiry { get; } = new();
        public ConcurrentQueue<string> Commands { get; } = new();
        public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

        public static FakeMemcached Start(string? cluster = null)
        {
            var server = new FakeMemcached(cluster);
            server._listener.Start();
            _ = server.AcceptAsync();
            return server;
        }

        private async Task AcceptAsync()
        {
            try
            {
                while (!_stop.IsCancellationRequested)
                {
                    var client = await _listener.AcceptTcpClientAsync(_stop.Token);
                    _ = ServeAsync(client);
                }
            }
            catch (OperationCanceledException) { }
            catch (ObjectDisposedException) { }
        }

        private async Task ServeAsync(TcpClient client)
        {
            using var connection = client;
            var stream = client.GetStream();
            var reader = new StreamReader(stream, Encoding.ASCII);
            async Task Send(string text) => await stream.WriteAsync(Encoding.ASCII.GetBytes(text));
            try
            {
                while (await reader.ReadLineAsync(_stop.Token) is { } line)
                {
                    Commands.Enqueue(line);
                    var p = line.Split(' ');
                    switch (p[0])
                    {
                        case "get":
                            if (_items.TryGetValue(p[1], out var item))
                                await Send($"VALUE {p[1]} {item.Flags} {item.Data.Length}\r\n{Encoding.Latin1.GetString(item.Data)}\r\n");
                            await Send("END\r\n");
                            break;
                        case "set":
                            var buffer = new char[int.Parse(p[4]) + 2];
                            await reader.ReadBlockAsync(buffer, _stop.Token);
                            _items[p[1]] = (Encoding.Latin1.GetBytes(buffer, 0, buffer.Length - 2), uint.Parse(p[2]));
                            Expiry[p[1]] = long.Parse(p[3]);
                            await Send("STORED\r\n");
                            break;
                        case "delete":
                            await Send(_items.TryRemove(p[1], out _) ? "DELETED\r\n" : "NOT_FOUND\r\n");
                            break;
                        case "touch":
                            await Send(_items.ContainsKey(p[1]) ? "TOUCHED\r\n" : "NOT_FOUND\r\n");
                            break;
                        case "config" when _cluster is not null:
                            await Send($"CONFIG cluster 0 {_cluster.Length}\r\n{_cluster}\r\nEND\r\n");
                            break;
                        default:
                            await Send("ERROR\r\n");
                            break;
                    }
                }
            }
            catch (Exception) when (_stop.IsCancellationRequested) { }
            catch (IOException) { }
        }

        public async ValueTask DisposeAsync()
        {
            await _stop.CancelAsync();
            _listener.Stop();
            _stop.Dispose();
        }
    }
}
