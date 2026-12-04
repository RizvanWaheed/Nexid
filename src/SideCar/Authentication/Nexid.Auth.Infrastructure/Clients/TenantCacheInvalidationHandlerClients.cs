using Microsoft.Extensions.Caching.Memory;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;

namespace Nexid.Auth.Clients;

public sealed class TenantCacheInvalidationHandlerClients(IMemoryCache cache) : EventHandlerMessaging<TenantChangedEvents>
{
    protected override Task HandleAsync(TenantChangedEvents e, CancellationToken ct)
    {
        cache.Remove($"tenant:id:{e.ChangedTenantId:N}");
        return Task.CompletedTask;
    }
}
