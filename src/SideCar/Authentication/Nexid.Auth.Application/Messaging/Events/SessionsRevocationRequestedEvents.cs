namespace Nexid.Auth.Messaging.Events;

public sealed record SessionsRevocationRequestedEvents(Guid UserId, string Reason) : IntegrationEventMessaging;
