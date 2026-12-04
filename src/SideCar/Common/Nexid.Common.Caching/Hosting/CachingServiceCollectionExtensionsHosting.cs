using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nexid.Common.Caching.Configuration;

namespace Nexid.Common.Caching.Hosting;

public static class CachingServiceCollectionExtensionsHosting
{
    /// <summary>
    /// Registers the shared <see cref="IDistributedCache"/> from the <c>Cache</c> section (validated at start-up), or from
    /// <c>ConnectionStrings:Redis</c> when there is no <c>Cache</c> section. <paramref name="instanceName"/> prefixes every key
    /// (<c>nexid-authz:</c> for the authorization platform).
    /// </summary>
    public static IServiceCollection AddNexidDistributedCache(this IServiceCollection services, IConfiguration configuration, string instanceName = "")
    {
        services.AddOptions<CacheOptionsConfiguration>()
            .Configure(o => Bind(configuration, o))
            .ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<CacheOptionsConfiguration>, CacheOptionsValidatorConfiguration>());
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<DistributedCacheFactoryHosting>();
        services.RemoveAll<IDistributedCache>();
        services.AddSingleton<IDistributedCache>(sp => sp.GetRequiredService<DistributedCacheFactoryHosting>().Create(
            sp.GetRequiredService<IOptions<CacheOptionsConfiguration>>().Value, instanceName,
            sp.GetRequiredService<ILoggerFactory>(), sp.GetRequiredService<TimeProvider>()));
        services.AddHealthChecks().AddCheck<CacheHealthCheckHosting>("cache", tags: ["ready"]);
        return services;
    }

    /// <summary>The <c>Cache</c> section, or the pre-1.5 <c>ConnectionStrings:Redis</c> as a self-hosted Redis.</summary>
    public static void Bind(IConfiguration configuration, CacheOptionsConfiguration options)
    {
        var section = configuration.GetSection(CacheOptionsConfiguration.Section);
        if (section.Exists()) section.Bind(options);
        else if (configuration.GetConnectionString("Redis") is { Length: > 0 } legacy)
        {
            options.Kind = CacheKindConfiguration.Redis;
            options.Configuration = legacy;
        }
    }
}
