using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Session.Application.Abstractions;

namespace Nexid.Session.Application.EventHandlers;

public sealed class UserErasedHandlerEventHandlers(ISessionDbContextAbstractions db) : EventHandlerMessaging<UserErasedEvents>
{
    protected override async Task HandleAsync(UserErasedEvents e, CancellationToken ct)
    {
        await db.Sessions.IgnoreQueryFilters().Where(s => s.UserId == e.UserId).ExecuteDeleteAsync(ct);
        await db.PendingLogins.IgnoreQueryFilters().Where(p => p.UserId == e.UserId).ExecuteDeleteAsync(ct);
        await db.UserFactors.IgnoreQueryFilters().Where(f => f.UserId == e.UserId).ExecuteDeleteAsync(ct);
    }
}
