using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Nexid.Auth.Tenancy;
using Nexid.Session.Infrastructure.Persistence;

namespace Nexid.Session.Infrastructure.Workers;

/// <summary>Removes old session rows, expired pending sign-ins and consumed-assertion markers.</summary>
public sealed class SessionCleanupWorker(IServiceScopeFactory scopes, TimeProvider time, ILogger<SessionCleanupWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(15), time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                scope.ServiceProvider.GetRequiredService<ITenantContextTenancy>().EnterSystemScope();
                var db = scope.ServiceProvider.GetRequiredService<SessionDbContextPersistence>();
                var now = time.GetUtcNow();
                var cutoff = now.AddDays(-30);
                await db.Sessions.IgnoreQueryFilters().Where(s => s.ExpiresAt < cutoff || s.RevokedAt < cutoff).ExecuteDeleteAsync(stoppingToken);
                await db.PendingLogins.IgnoreQueryFilters().Where(p => p.ExpiresAt < now).ExecuteDeleteAsync(stoppingToken);
                await db.ConsumedAssertions.Where(a => a.ExpiresAt < now.AddMinutes(-5)).ExecuteDeleteAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Session cleanup failed");
            }
        }
    }
}
