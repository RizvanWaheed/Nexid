namespace Nexid.Auth.Messaging.Events;

/// <summary>A biometric subject was registered (bio-subjects); every modality service seeds its replica. UserId links a Nexid user's own biometric identity.</summary>
public sealed record BiometricSubjectRegisteredEvents(Guid SubjectId, string ExternalId, Guid? UserId, string Status, DateTimeOffset Version) : IntegrationEventMessaging;
