namespace Nexid.Auth.Messaging.Events;

public sealed record FactorRemovedEvents(Guid UserId, string Method) : IntegrationEventMessaging;
