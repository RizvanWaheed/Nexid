using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenIddict.Abstractions;

namespace Nexid.Protocol.OAuth.Infrastructure.Workers;

/// <summary>Removes expired/revoked tokens and orphaned authorizations from the shared store (owned by this service).</summary>
public sealed class TokenPruningWorker(IServiceScopeFactory scopes, TimeProvider time, ILogger<TokenPruningWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1), time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var threshold = time.GetUtcNow().AddDays(-14);
                var tokens = await scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>().PruneAsync(threshold, stoppingToken);
                var auths = await scope.ServiceProvider.GetRequiredService<IOpenIddictAuthorizationManager>().PruneAsync(threshold, stoppingToken);
                if (tokens + auths > 0) logger.LogInformation("Pruned {Tokens} tokens and {Authorizations} authorizations", tokens, auths);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Token pruning failed");
            }
        }
    }
}
