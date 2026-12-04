using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nexid.Auth.Messaging;
using Nexid.Auth.Persistence;
using Nexid.Protocols.OpenIddict;
using Nexid.Common.Persistence;

namespace Nexid.Protocol.Oidc.Infrastructure.Persistence;

public static class StoreReadinessPersistence
{
    /// <summary>Blocks start-up until the OAuth service has created the shared token store (and the event bus).</summary>
    public static async Task WaitForTokenStoreAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OidcStoreDbContextPersistence>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(StoreReadinessPersistence));
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var ready = await db.TableExistsAsync(NexidScopes.StoreSchema, "OpenIddictTokens", ct)
                            && await db.TableExistsAsync(BusModelMessaging.Schema, "leases", ct);
                if (ready) return;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogDebug(ex, "Token store not reachable yet");
            }
            if (attempt % 10 == 1) logger.LogWarning("Waiting for the OAuth service to create the token store (attempt {Attempt})", attempt);
            await Task.Delay(TimeSpan.FromSeconds(3), ct);
        }
    }
}
