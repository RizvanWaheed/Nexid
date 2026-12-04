namespace Nexid.Auth.Messaging.Events;

public sealed record ApplicationDeletedEvents(Guid ApplicationId) : IntegrationEventMessaging;
