using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nexid.Common.Caching.Configuration;
using Nexid.Common.Caching.Memcached;
using Nexid.Common.Caching.Redis;

namespace Nexid.Common.Caching.Hosting;

/// <summary>
/// Creates the <see cref="IDistributedCache"/> for a <see cref="CacheOptionsConfiguration"/>, with or without dependency
/// injection (the authorization SDK builds one for the platform's entitlement entries). Redis kinds use Microsoft's
/// <see cref="RedisCache"/> (entries are hashes with a <c>data</c> field); Memcached kinds store the value itself.
/// </summary>
public sealed class DistributedCacheFactoryHosting : IAsyncDisposable
{
    private readonly List<IAsyncDisposable> _owned = [];

    public IDistributedCache Create(CacheOptionsConfiguration options, string instanceName, ILoggerFactory loggers, TimeProvider? time = null)
    {
        time ??= TimeProvider.System;
        var errors = CacheOptionsValidatorConfiguration.Errors(options);
        if (errors.Count > 0) throw new OptionsValidationException(CacheOptionsConfiguration.Section, typeof(CacheOptionsConfiguration), errors);

        switch (CacheProfileConfiguration.For(options.Kind).Engine)
        {
            case CacheEngineConfiguration.Redis:
                var redis = new RedisCache(Options.Create(new RedisCacheOptions
                {
                    InstanceName = instanceName,
                    // Connected lazily on first use, so the token sources and Entra ID sign-in run off the start-up path.
                    ConnectionMultiplexerFactory = () => RedisConnectionFactoryRedis.ConnectAsync(options, loggers, time, Track),
                }));
                _owned.Add(new DisposableAdapter(redis));
                return redis;
            case CacheEngineConfiguration.Memcached:
                var memcached = new MemcachedDistributedCacheMemcached(options, instanceName, loggers.CreateLogger<MemcachedDistributedCacheMemcached>(), time);
                Track(memcached);
                return memcached;
            default:
                return new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
        }
    }

    private void Track(IAsyncDisposable disposable)
    {
        lock (_owned) _owned.Add(disposable);
    }

    public async ValueTask DisposeAsync()
    {
        IAsyncDisposable[] owned;
        lock (_owned) owned = [.. _owned];
        foreach (var item in owned) await item.DisposeAsync().ConfigureAwait(false);
    }

    private sealed class DisposableAdapter(IDisposable inner) : IAsyncDisposable
    {
        public ValueTask DisposeAsync()
        {
            inner.Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
