using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Protocol.OAuth.Application.Abstractions;

namespace Nexid.Protocol.OAuth.Application.EventHandlers;

public sealed class UserErasedHandlerEventHandlers(ITokenRevokerAbstractions revoker) : EventHandlerMessaging<UserErasedEvents>
{
    protected override Task HandleAsync(UserErasedEvents e, CancellationToken ct) => revoker.RevokeSubjectAsync(e.UserId, ct);
}
