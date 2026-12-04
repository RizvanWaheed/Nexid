using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Passkey.Application.Services;

namespace Nexid.Auth.Passkey.Application.EventHandlers;

public sealed class MfaResetRequestedHandlerEventHandlers(PasskeyCredentialService webauthn) : EventHandlerMessaging<MfaResetRequestedEvents>
{
    protected override Task HandleAsync(MfaResetRequestedEvents e, CancellationToken ct) => webauthn.RemoveAllAsync(e.UserId, e.TenantId, "admin_reset", ct);
}
