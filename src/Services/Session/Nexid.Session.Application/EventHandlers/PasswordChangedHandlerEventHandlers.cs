using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Session.Application.Services;

namespace Nexid.Session.Application.EventHandlers;

public sealed class PasswordChangedHandlerEventHandlers(SessionManagerServices sessions) : EventHandlerMessaging<PasswordChangedEvents>
{
    protected override Task HandleAsync(PasswordChangedEvents e, CancellationToken ct) =>
        sessions.RevokeAllForUserAsync(e.UserId, e.KeepSessionId, null, "password_changed", ct);
}
