namespace Nexid.Auth.Messaging.Events;

/// <summary>Every service deletes the personal data it holds for the subject.</summary>
public sealed record UserErasedEvents(Guid UserId, Guid? RequestId) : IntegrationEventMessaging;
