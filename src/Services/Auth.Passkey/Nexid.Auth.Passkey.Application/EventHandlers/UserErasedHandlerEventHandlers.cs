using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Passkey.Application.Services;

namespace Nexid.Auth.Passkey.Application.EventHandlers;

public sealed class UserErasedHandlerEventHandlers(PasskeyCredentialService webauthn) : EventHandlerMessaging<UserErasedEvents>
{
    protected override Task HandleAsync(UserErasedEvents e, CancellationToken ct) => webauthn.RemoveAllAsync(e.UserId, e.TenantId, "erasure", ct);
}
