namespace Nexid.Auth.Messaging;

/// <summary>Typed handler base. Delivery is at-least-once: handlers must be idempotent.</summary>
public abstract class EventHandlerMessaging<TEvent> : IEventHandlerMessaging where TEvent : IntegrationEventMessaging
{
    public Type EventType => typeof(TEvent);

    public Task HandleAsync(IntegrationEventMessaging integrationEvent, CancellationToken ct) => HandleAsync((TEvent)integrationEvent, ct);

    protected abstract Task HandleAsync(TEvent integrationEvent, CancellationToken ct);
}
