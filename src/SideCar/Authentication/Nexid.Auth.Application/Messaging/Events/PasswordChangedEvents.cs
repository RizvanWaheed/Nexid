namespace Nexid.Auth.Messaging.Events;

/// <summary>Other sessions are revoked; <see cref="KeepSessionId"/> survives (self-service change).</summary>
public sealed record PasswordChangedEvents(Guid UserId, Guid? KeepSessionId) : IntegrationEventMessaging;
