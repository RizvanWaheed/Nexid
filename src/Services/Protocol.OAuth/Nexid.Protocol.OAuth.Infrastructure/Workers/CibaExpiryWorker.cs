using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Infrastructure.Workers;

/// <summary>Every minute: backchannel authentication requests past their expiry are marked expired; finished ones are deleted after a day.</summary>
public sealed class CibaExpiryWorker(IServiceScopeFactory scopes, TimeProvider time, ILogger<CibaExpiryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<CibaService>().ExpireAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Expiring backchannel authentication requests failed");
            }
        }
    }
}
