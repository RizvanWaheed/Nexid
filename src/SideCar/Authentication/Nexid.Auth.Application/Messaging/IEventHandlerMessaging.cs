namespace Nexid.Auth.Messaging;

public interface IEventHandlerMessaging
{
    Type EventType { get; }
    Task HandleAsync(IntegrationEventMessaging integrationEvent, CancellationToken ct);
}
