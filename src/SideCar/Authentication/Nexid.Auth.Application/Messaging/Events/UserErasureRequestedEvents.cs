namespace Nexid.Auth.Messaging.Events;

/// <summary>LGPD erasure: the Directory pseudonymises the identity and emits <see cref="UserErasedEvents"/>.</summary>
public sealed record UserErasureRequestedEvents(Guid UserId, Guid RequestId) : IntegrationEventMessaging;
