namespace Nexid.Auth.Messaging.Events;

/// <summary>A template was enrolled in a modality (slug). For a user-linked subject the sign-in service projects it as a factor (biometric:{slug}).</summary>
public sealed record BiometricEnrolledEvents(Guid SubjectId, Guid? UserId, string Modality, Guid TemplateId) : IntegrationEventMessaging;
