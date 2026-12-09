using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Otp.Application.Services;

namespace Nexid.Auth.Otp.Application.EventHandlers;

/// <summary>An administrator reset the user's MFA: e-mail, SMS and push factors are removed with the others.</summary>
public sealed class MfaResetRequestedHandlerEventHandlers(OtpFactorService factors) : EventHandlerMessaging<MfaResetRequestedEvents>
{
    protected override Task HandleAsync(MfaResetRequestedEvents e, CancellationToken ct) => factors.RemoveAllAsync(e.UserId, "admin_reset", ct);
}
