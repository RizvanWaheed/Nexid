using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Protocol.OAuth.Application.Abstractions;
using Nexid.Auth.SharedKernel;

namespace Nexid.Protocol.OAuth.Application.EventHandlers;

/// <summary>Leavers and suspended users lose every refresh token immediately.</summary>
public sealed class UserStatusChangedHandlerEventHandlers(ITokenRevokerAbstractions revoker) : EventHandlerMessaging<UserStatusChangedEvents>
{
    protected override Task HandleAsync(UserStatusChangedEvents e, CancellationToken ct) =>
        e.Status == UserStatusDomain.Active ? Task.CompletedTask : revoker.RevokeSubjectAsync(e.UserId, ct);
}
