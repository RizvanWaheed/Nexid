using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Totp.Application.Services;

namespace Nexid.Auth.Totp.Application.EventHandlers;

public sealed class UserErasedHandlerEventHandlers(TotpService totp) : EventHandlerMessaging<UserErasedEvents>
{
    protected override Task HandleAsync(UserErasedEvents e, CancellationToken ct) => totp.RemoveAsync(e.UserId, "erasure", ct);
}
