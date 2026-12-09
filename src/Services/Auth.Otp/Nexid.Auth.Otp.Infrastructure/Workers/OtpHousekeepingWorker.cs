using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Nexid.Auth.Otp.Domain;
using Nexid.Auth.Otp.Infrastructure.Persistence;
using Nexid.Auth.Tenancy;
using Nexid.Common.Persistence.Leases;

namespace Nexid.Auth.Otp.Infrastructure.Workers;

/// <summary>Deletes codes, links, activations and push requests a day after they expire (one replica at a time).</summary>
public sealed class OtpHousekeepingWorker(IServiceScopeFactory scopes, TimeProvider time, ILogger<OtpHousekeepingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(30), time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                scope.ServiceProvider.GetRequiredService<ITenantContextTenancy>().EnterSystemScope();
                var db = scope.ServiceProvider.GetRequiredService<OtpDbContextPersistence>();
                if (!await db.TryAcquireLeaseAsync("otp.housekeeping", TimeSpan.FromMinutes(20), time, stoppingToken)) continue;
                var cutoff = time.GetUtcNow().AddDays(-1);
                var codes = await db.Challenges.IgnoreQueryFilters().Where(c => c.ExpiresAt < cutoff).ExecuteDeleteAsync(stoppingToken);
                var pushes = await db.PushChallenges.IgnoreQueryFilters().Where(c => c.ExpiresAt < cutoff).ExecuteDeleteAsync(stoppingToken);
                var activations = await db.Activations.IgnoreQueryFilters().Where(a => a.ExpiresAt < cutoff).ExecuteDeleteAsync(stoppingToken);
                if (codes + pushes + activations > 0)
                    logger.LogInformation("Removed {Codes} codes and links, {Push} push requests and {Activations} activation codes", codes, pushes, activations);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "OTP housekeeping failed");
            }
        }
    }
}
