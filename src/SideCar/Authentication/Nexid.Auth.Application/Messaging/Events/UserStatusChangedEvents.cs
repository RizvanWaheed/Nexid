using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Messaging.Events;

/// <summary>Joiner/mover/leaver transition. Non-active states revoke sessions and tokens everywhere.</summary>
public sealed record UserStatusChangedEvents(Guid UserId, UserStatusDomain Status, string Reason) : IntegrationEventMessaging;
