using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Nexid.Protocol.Saml.Infrastructure.Persistence;

namespace Nexid.Protocol.Saml.Infrastructure.Workers;

/// <summary>Prunes the replay cache, abandoned logout chains and SSO participations older than any session can live.</summary>
public sealed class SamlHousekeepingWorker(IServiceScopeFactory scopes, TimeProvider time, ILogger<SamlHousekeepingWorker> logger) : BackgroundService
{
    private static readonly TimeSpan ParticipationRetention = TimeSpan.FromDays(31);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(15), time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<SamlDbContextPersistence>();
                var now = time.GetUtcNow();
                var replay = await db.ConsumedAssertions.Where(a => a.ExpiresAt < now).ExecuteDeleteAsync(stoppingToken);
                var chains = await db.LogoutChains.IgnoreQueryFilters().Where(c => c.ExpiresAt < now).ExecuteDeleteAsync(stoppingToken);
                var cutoff = now - ParticipationRetention;
                var participations = await db.Participations.IgnoreQueryFilters().Where(p => p.CreatedAt < cutoff).ExecuteDeleteAsync(stoppingToken);
                if (replay + chains + participations > 0)
                    logger.LogInformation("SAML housekeeping removed {Replay} replay entries, {Chains} logout chains, {Participations} participations",
                        replay, chains, participations);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "SAML housekeeping failed");
            }
        }
    }
}
