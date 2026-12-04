namespace Nexid.Auth.Messaging;

public interface IEventPublisherMessaging
{
    /// <summary>Adds the event to the outbox of the service DbContext; it is committed with the next SaveChanges.</summary>
    void Enqueue(IntegrationEventMessaging integrationEvent);

    /// <summary>Enqueues and saves immediately.</summary>
    Task PublishAsync(IntegrationEventMessaging integrationEvent, CancellationToken ct = default);
}
