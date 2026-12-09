using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Infrastructure.Workers;

/// <summary>Hourly: deletes self-registered clients (RFC 7591, metadata documents) unused for longer than their organisation allows.</summary>
public sealed class SelfRegisteredClientExpiryWorker(IServiceScopeFactory scopes, TimeProvider time, ILogger<SelfRegisteredClientExpiryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1), time);
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var expired = await scope.ServiceProvider.GetRequiredService<ClientRegistrationService>().ExpireUnusedAsync(stoppingToken);
                if (expired > 0) logger.LogInformation("Deleted {Count} unused self-registered clients", expired);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Expiring self-registered clients failed");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
