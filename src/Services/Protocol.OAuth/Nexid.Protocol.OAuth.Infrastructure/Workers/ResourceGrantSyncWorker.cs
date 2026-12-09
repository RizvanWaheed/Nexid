using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Infrastructure.Workers;

/// <summary>
/// At start-up, rewrites every client's permitted API resources (RFC 8707) into its OpenIddict application, so changes
/// to <c>Nexid:OAuth:Resources</c> (added scopes, a removed resource) take effect without touching each application.
/// Retries until the store is reachable.
/// </summary>
public sealed class ResourceGrantSyncWorker(IServiceScopeFactory scopes, TimeProvider time, ILogger<ResourceGrantSyncWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        for (var attempt = 1; !stoppingToken.IsCancellationRequested; attempt++)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var count = await scope.ServiceProvider.GetRequiredService<ApiResourceService>().SyncAllAsync(stoppingToken);
                if (count > 0) logger.LogInformation("API resource grants synchronised for {Clients} clients", count);
                return;
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "API resource grants not synchronised yet (attempt {Attempt})", attempt);
                await Task.Delay(TimeSpan.FromSeconds(Math.Min(60, 5 * attempt)), time, stoppingToken);
            }
        }
    }
}
