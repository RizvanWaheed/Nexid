using System.Text.Json;
using Nexid.Auth.Persistence;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;

namespace Nexid.Auth.Messaging;

/// <summary>Transactional outbox: events are rows in bus.events written in the same transaction as the business change.</summary>
public sealed class EventPublisherMessaging<TContext>(TContext db, ITenantContextTenancy tenant, InternalTokenServiceSecurity tokens) : IEventPublisherMessaging
    where TContext : ServiceDbContextPersistence
{
    public void Enqueue(IntegrationEventMessaging integrationEvent)
    {
        var e = integrationEvent.TenantId is null && tenant.TenantId is Guid tid ? integrationEvent with { TenantId = tid } : integrationEvent;
        db.OutboxEvents.Add(new EventEnvelopeMessaging
        {
            Type = EventTypeRegistryMessaging.NameOf(e.GetType()),
            TenantId = e.TenantId,
            Payload = JsonSerializer.Serialize(e, e.GetType(), EventTypeRegistryMessaging.Json),
            Producer = tokens.ServiceName,
            OccurredAt = e.OccurredAt,
        });
    }

    public async Task PublishAsync(IntegrationEventMessaging integrationEvent, CancellationToken ct = default)
    {
        Enqueue(integrationEvent);
        await db.SaveChangesAsync(ct);
    }
}
