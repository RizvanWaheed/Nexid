using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Session.Application.Services;

namespace Nexid.Session.Application.EventHandlers;

/// <summary>Privilege change forces re-authentication so the new role is reflected in the session.</summary>
public sealed class UserAdminRoleChangedHandlerEventHandlers(SessionManagerServices sessions) : EventHandlerMessaging<UserAdminRoleChangedEvents>
{
    protected override Task HandleAsync(UserAdminRoleChangedEvents e, CancellationToken ct) =>
        sessions.RevokeAllForUserAsync(e.UserId, null, null, "admin_role_changed", ct);
}
