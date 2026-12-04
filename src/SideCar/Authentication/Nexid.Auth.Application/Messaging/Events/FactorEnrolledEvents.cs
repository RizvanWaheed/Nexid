namespace Nexid.Auth.Messaging.Events;

/// <summary>A second factor became available ("totp" or "webauthn"); projected by the Session service.</summary>
public sealed record FactorEnrolledEvents(Guid UserId, string Method) : IntegrationEventMessaging;
