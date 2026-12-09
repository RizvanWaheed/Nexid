namespace Nexid.Auth.Messaging.Events;

/// <summary>A biometric subject was suspended or reactivated; suspended subjects can neither enroll nor match.</summary>
public sealed record BiometricSubjectStatusChangedEvents(Guid SubjectId, string ExternalId, Guid? UserId, string Status, DateTimeOffset Version) : IntegrationEventMessaging;
