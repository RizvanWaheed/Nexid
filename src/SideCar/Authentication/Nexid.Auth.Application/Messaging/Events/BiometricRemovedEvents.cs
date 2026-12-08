namespace Nexid.Auth.Messaging.Events;

/// <summary>Templates were removed in a modality; with RemainingTemplates = 0 the factor biometric:{slug} goes away.</summary>
public sealed record BiometricRemovedEvents(Guid SubjectId, Guid? UserId, string Modality, int RemainingTemplates) : IntegrationEventMessaging;
