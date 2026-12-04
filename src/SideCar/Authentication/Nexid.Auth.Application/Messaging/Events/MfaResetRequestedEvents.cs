namespace Nexid.Auth.Messaging.Events;

/// <summary>Administrator reset: every second-factor service deletes the user's enrolments.</summary>
public sealed record MfaResetRequestedEvents(Guid UserId) : IntegrationEventMessaging;
