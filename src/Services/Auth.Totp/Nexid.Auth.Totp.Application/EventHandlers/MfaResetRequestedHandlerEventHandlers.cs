using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Totp.Application.Services;

namespace Nexid.Auth.Totp.Application.EventHandlers;

public sealed class MfaResetRequestedHandlerEventHandlers(TotpService totp) : EventHandlerMessaging<MfaResetRequestedEvents>
{
    protected override Task HandleAsync(MfaResetRequestedEvents e, CancellationToken ct) => totp.RemoveAsync(e.UserId, "admin_reset", ct);
}
