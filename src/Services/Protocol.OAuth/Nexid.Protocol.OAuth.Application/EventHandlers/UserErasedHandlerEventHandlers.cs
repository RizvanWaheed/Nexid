using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Protocol.OAuth.Application.Abstractions;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.EventHandlers;

/// <summary>Right to erasure: the user's tokens are revoked and their backchannel authentication requests and user code deleted.</summary>
public sealed class UserErasedHandlerEventHandlers(ITokenRevokerAbstractions revoker, CibaService ciba) : EventHandlerMessaging<UserErasedEvents>
{
    protected override async Task HandleAsync(UserErasedEvents e, CancellationToken ct)
    {
        await revoker.RevokeSubjectAsync(e.UserId, ct);
        await ciba.EraseAsync(e.UserId, ct);
    }
}
