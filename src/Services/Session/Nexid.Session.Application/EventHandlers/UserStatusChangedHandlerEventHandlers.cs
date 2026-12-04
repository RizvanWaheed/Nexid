using Nexid.Auth.SharedKernel;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Session.Application.Services;

namespace Nexid.Session.Application.EventHandlers;

public sealed class UserStatusChangedHandlerEventHandlers(SessionManagerServices sessions) : EventHandlerMessaging<UserStatusChangedEvents>
{
    protected override Task HandleAsync(UserStatusChangedEvents e, CancellationToken ct) =>
        e.Status == UserStatusDomain.Active ? Task.CompletedTask : sessions.RevokeAllForUserAsync(e.UserId, null, null, $"user_{e.Status}".ToLowerInvariant(), ct);
}
