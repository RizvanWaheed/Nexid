using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Session.Application.Services;

namespace Nexid.Session.Application.EventHandlers;

public sealed class SessionsRevocationRequestedHandlerEventHandlers(SessionManagerServices sessions) : EventHandlerMessaging<SessionsRevocationRequestedEvents>
{
    protected override Task HandleAsync(SessionsRevocationRequestedEvents e, CancellationToken ct) =>
        sessions.RevokeAllForUserAsync(e.UserId, null, null, e.Reason, ct);
}
