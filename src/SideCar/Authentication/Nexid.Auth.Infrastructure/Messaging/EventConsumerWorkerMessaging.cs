using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Nexid.Auth.Persistence;
using Nexid.Common.Persistence.Leases;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;

namespace Nexid.Auth.Messaging;

/// <summary>
/// Consumes bus.events in sequence order. Each cycle first runs the <see cref="EventSequencerMessaging"/> (whichever replica of any
/// service holds its lease), then reads this service's subscribed types after its offset. A per-consumer lease makes one
/// replica process at a time; the offset only advances past handled (or dead-lettered) events, so delivery is
/// at-least-once and in order. Portable across all supported engines.
/// </summary>
public sealed class EventConsumerWorkerMessaging<TContext>(
    IServiceScopeFactory scopes,
    EventSubscriptionsMessaging subscriptions,
    InternalTokenServiceSecurity tokens,
    TimeProvider time,
    ILogger<EventConsumerWorkerMessaging<TContext>> logger) : BackgroundService
    where TContext : ServiceDbContextPersistence
{
    private const int MaxAttempts = 8;
    private const int BatchSize = 100;
    private static readonly TimeSpan LeaseTtl = TimeSpan.FromSeconds(60);
    private readonly ConcurrentDictionary<long, int> _attempts = new();
    private string Consumer => tokens.ServiceName;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1), time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using (var scope = scopes.CreateAsyncScope())
                {
                    scope.ServiceProvider.GetRequiredService<ITenantContextTenancy>().EnterSystemScope();
                    await EventSequencerMessaging.RunAsync(scope.ServiceProvider.GetRequiredService<TContext>(), time, stoppingToken);
                }
                if (subscriptions.Types.Count == 0) continue;
                while (await ProcessBatchAsync(stoppingToken) == BatchSize) { }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Event consumer {Consumer} failed", Consumer);
                await Task.Delay(TimeSpan.FromSeconds(5), time, stoppingToken);
            }
        }
    }

    private async Task<int> ProcessBatchAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<ITenantContextTenancy>().EnterSystemScope();
        var db = scope.ServiceProvider.GetRequiredService<TContext>();
        var consumer = Consumer;
        if (!await db.TryAcquireLeaseAsync("bus.consumer:" + consumer, LeaseTtl, time, ct)) return 0;

        var offset = await db.ConsumerOffsets.AsNoTracking().FirstOrDefaultAsync(o => o.Consumer == consumer, ct);
        if (offset is null)
        {
            db.ConsumerOffsets.Add(new ConsumerOffsetMessaging { Consumer = consumer, LastSequence = 0, UpdatedAt = time.GetUtcNow() });
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateException) { /* created concurrently */ }
            db.ChangeTracker.Clear();
            offset = await db.ConsumerOffsets.AsNoTracking().FirstAsync(o => o.Consumer == consumer, ct);
        }

        var types = subscriptions.Types.ToList();
        var last = offset.LastSequence;
        var batch = await db.OutboxEvents.AsNoTracking()
            .Where(e => e.Sequence > last && types.Contains(e.Type))
            .OrderBy(e => e.Sequence)
            .Take(BatchSize)
            .Select(e => new { e.Id, Sequence = e.Sequence!.Value, e.Type, e.TenantId, e.Payload })
            .ToListAsync(ct);

        var processed = 0;
        var position = last;
        foreach (var row in batch)
        {
            if (!await DispatchAsync(row.Id, row.Type, row.TenantId, row.Payload, ct)) break;
            position = row.Sequence;
            processed++;
        }

        if (processed > 0)
        {
            var now = time.GetUtcNow();
            // Optimistic: only advances from the position this replica read (guards against a lease takeover mid-batch).
            await db.ConsumerOffsets.Where(o => o.Consumer == consumer && o.LastSequence == last)
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.LastSequence, position).SetProperty(o => o.UpdatedAt, now), ct);
        }
        return processed == batch.Count ? batch.Count : 0;
    }

    /// <returns>True when the event is done (handled or dead-lettered).</returns>
    private async Task<bool> DispatchAsync(long id, string type, Guid? tenantId, string payload, CancellationToken ct)
    {
        try
        {
            var integrationEvent = EventTypeRegistryMessaging.Deserialize(type, payload);
            if (integrationEvent is null) return true;

            await using var scope = scopes.CreateAsyncScope();
            var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContextTenancy>();
            tenantContext.EnterSystemScope();
            AmbientTenantTenancy.Current = null;
            if (tenantId is Guid tid && await scope.ServiceProvider.GetRequiredService<ITenantDirectoryTenancy>().GetByIdAsync(tid, ct) is { } tenant)
                tenantContext.Set(tenant);

            foreach (var handler in scope.ServiceProvider.GetServices<IEventHandlerMessaging>().Where(h => h.EventType == integrationEvent.GetType()))
                await handler.HandleAsync(integrationEvent, ct);

            _attempts.TryRemove(id, out _);
            return true;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            var attempts = _attempts.AddOrUpdate(id, 1, (_, n) => n + 1);
            logger.LogWarning(ex, "Handling {Type} #{Id} failed (attempt {Attempt})", type, id, attempts);
            if (attempts < MaxAttempts) return false;

            await using var scope = scopes.CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<ITenantContextTenancy>().EnterSystemScope();
            var db = scope.ServiceProvider.GetRequiredService<TContext>();
            db.DeadLetters.Add(new DeadLetterMessaging { Consumer = Consumer, EventId = id, Type = type, Error = ex.ToString(), FailedAt = time.GetUtcNow() });
            await db.SaveChangesAsync(ct);
            _attempts.TryRemove(id, out _);
            logger.LogError("Event {Type} #{Id} dead-lettered by {Consumer}", type, id, Consumer);
            return true;
        }
    }
}
