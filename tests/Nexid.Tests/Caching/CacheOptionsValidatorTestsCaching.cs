using Nexid.Common.Caching.Configuration;

namespace Nexid.Tests.Caching;

public sealed class CacheOptionsValidatorTestsCaching
{
    private static IReadOnlyList<string> Errors(Action<CacheOptionsConfiguration> configure)
    {
        var options = new CacheOptionsConfiguration();
        configure(options);
        return CacheOptionsValidatorConfiguration.Errors(options);
    }

    [Fact]
    public void Memory_needs_nothing() => Assert.Empty(Errors(_ => { }));

    [Theory]
    [InlineData(CacheKindConfiguration.AwsElastiCacheValkey)]
    [InlineData(CacheKindConfiguration.AwsElastiCacheRedisOss)]
    public void ElastiCache_accepts_iam_with_user_cache_name_and_region(CacheKindConfiguration kind) =>
        Assert.Empty(Errors(o =>
        {
            o.Kind = kind;
            o.Endpoints.Add("master.nexid.abc123.euw1.cache.amazonaws.com");
            o.Authentication = CacheAuthenticationConfiguration.AwsIam;
            o.User = "nexid-services";
            o.AwsIam.CacheName = "nexid";
            o.AwsIam.Region = "eu-west-1";
        }));

    [Fact]
    public void Iam_is_refused_on_the_wrong_cloud()
    {
        var errors = Errors(o =>
        {
            o.Kind = CacheKindConfiguration.AzureManagedRedis;
            o.Endpoints.Add("nexid.westeurope.redis.azure.net:10000");
            o.Authentication = CacheAuthenticationConfiguration.AwsIam;
        });
        Assert.Contains(errors, e => e.Contains("does not accept Cache:Authentication=AwsIam", StringComparison.Ordinal));
    }

    [Fact]
    public void Memorystore_for_memcached_has_no_tls() =>
        Assert.Contains(Errors(o =>
        {
            o.Kind = CacheKindConfiguration.GoogleMemorystoreMemcached;
            o.Endpoints.Add("10.0.0.5:11211");
            o.UseTls = true;
        }), e => e.Contains("no in-transit encryption", StringComparison.Ordinal));

    [Fact]
    public void Memorystore_for_valkey_uses_iam_not_passwords() =>
        Assert.NotEmpty(Errors(o =>
        {
            o.Kind = CacheKindConfiguration.GoogleMemorystoreValkey;
            o.Endpoints.Add("10.0.0.3:6379");
            o.Password = "secret";
        }));

    [Fact]
    public void Azure_cache_for_redis_defaults_to_tls_on_6380()
    {
        var profile = CacheProfileConfiguration.For(CacheKindConfiguration.AzureCacheForRedis);
        Assert.Equal(6380, profile.DefaultPort);
        Assert.True(new CacheOptionsConfiguration { Kind = CacheKindConfiguration.AzureCacheForRedis }.EffectiveTls);
    }

    [Fact]
    public void Every_kind_has_a_profile() =>
        Assert.All(Enum.GetValues<CacheKindConfiguration>(), k => Assert.Equal(k, CacheProfileConfiguration.For(k).Kind));

    [Theory]
    [InlineData("redis", 6379, "redis", 6379)]
    [InlineData("redis:6380", 6379, "redis", 6380)]
    [InlineData("[fd00::1]:7000", 6379, "fd00::1", 7000)]
    [InlineData("fd00::1", 6379, null, 0)]
    [InlineData("host:notaport", 6379, null, 0)]
    public void Endpoints_parse(string text, int defaultPort, string? host, int port)
    {
        var ok = EndpointConfiguration.TryParse(text, defaultPort, out var endpoint);
        Assert.Equal(host is not null, ok);
        if (ok) Assert.Equal(new EndpointConfiguration(host!, port), endpoint);
    }
}
