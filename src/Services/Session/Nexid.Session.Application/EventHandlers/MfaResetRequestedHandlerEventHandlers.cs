using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Session.Application.Services;

namespace Nexid.Session.Application.EventHandlers;

public sealed class MfaResetRequestedHandlerEventHandlers(SessionManagerServices sessions) : EventHandlerMessaging<MfaResetRequestedEvents>
{
    protected override Task HandleAsync(MfaResetRequestedEvents e, CancellationToken ct) =>
        sessions.RevokeAllForUserAsync(e.UserId, null, null, "mfa_reset", ct);
}
