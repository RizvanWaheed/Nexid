using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Otp.Application.Services;

namespace Nexid.Auth.Otp.Application.EventHandlers;

/// <summary>Erasure: the user's phone number, push devices and every outstanding code go.</summary>
public sealed class UserErasedHandlerEventHandlers(OtpFactorService factors) : EventHandlerMessaging<UserErasedEvents>
{
    protected override Task HandleAsync(UserErasedEvents e, CancellationToken ct) => factors.RemoveAllAsync(e.UserId, "erased", ct);
}
