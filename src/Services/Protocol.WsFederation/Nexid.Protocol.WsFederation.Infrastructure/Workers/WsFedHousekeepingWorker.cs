using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Nexid.Protocol.WsFederation.Infrastructure.Persistence;

namespace Nexid.Protocol.WsFederation.Infrastructure.Workers;

public sealed class WsFedHousekeepingWorker(IServiceScopeFactory scopes, TimeProvider time, ILogger<WsFedHousekeepingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1), time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var cutoff = time.GetUtcNow().AddDays(-31);
                await scope.ServiceProvider.GetRequiredService<WsFedDbContextPersistence>().Participations.IgnoreQueryFilters()
                    .Where(p => p.CreatedAt < cutoff).ExecuteDeleteAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "WS-Federation housekeeping failed");
            }
        }
    }
}
