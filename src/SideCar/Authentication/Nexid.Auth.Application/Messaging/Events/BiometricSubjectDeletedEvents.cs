namespace Nexid.Auth.Messaging.Events;

/// <summary>A biometric subject was deleted; every modality service erases its templates and keeps a tombstone.</summary>
public sealed record BiometricSubjectDeletedEvents(Guid SubjectId, Guid? UserId, DateTimeOffset Version) : IntegrationEventMessaging;
