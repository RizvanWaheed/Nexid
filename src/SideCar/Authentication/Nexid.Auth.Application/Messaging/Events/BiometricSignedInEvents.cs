namespace Nexid.Auth.Messaging.Events;

/// <summary>A user signed in or passed MFA with a modality (slug); the sign-in service records it as the factor's last use.</summary>
public sealed record BiometricSignedInEvents(Guid UserId, string Modality) : IntegrationEventMessaging;
