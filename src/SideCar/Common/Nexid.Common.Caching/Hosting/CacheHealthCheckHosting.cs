using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Nexid.Common.Caching.Configuration;

namespace Nexid.Common.Caching.Hosting;

/// <summary>
/// Reads a probe key. An unreachable cache makes the service Degraded, not Unhealthy: the services keep answering (flows
/// that need the cache fail individually), and orchestrators do not restart every replica because of a cache outage.
/// </summary>
public sealed class CacheHealthCheckHosting(IDistributedCache cache, IOptions<CacheOptionsConfiguration> options) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var profile = CacheProfileConfiguration.For(options.Value.Kind);
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(3));
            await cache.GetAsync("health:probe", timeout.Token).ConfigureAwait(false);
            return HealthCheckResult.Healthy(profile.DisplayName);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            return HealthCheckResult.Degraded($"{profile.DisplayName} unreachable", ex);
        }
    }
}
