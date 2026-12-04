using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Password.Application.Abstractions;

namespace Nexid.Auth.Password.Application.EventHandlers;

public sealed class UserErasedHandlerEventHandlers(IPasswordDbContextAbstractions db) : EventHandlerMessaging<UserErasedEvents>
{
    protected override async Task HandleAsync(UserErasedEvents e, CancellationToken ct)
    {
        await db.Credentials.IgnoreQueryFilters().Where(c => c.UserId == e.UserId).ExecuteDeleteAsync(ct);
        await db.Tokens.IgnoreQueryFilters().Where(t => t.UserId == e.UserId).ExecuteDeleteAsync(ct);
    }
}
