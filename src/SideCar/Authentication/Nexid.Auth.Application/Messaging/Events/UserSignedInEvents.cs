namespace Nexid.Auth.Messaging.Events;

public sealed record UserSignedInEvents(Guid UserId, Guid SessionId, IReadOnlyList<string> Amr) : IntegrationEventMessaging;
