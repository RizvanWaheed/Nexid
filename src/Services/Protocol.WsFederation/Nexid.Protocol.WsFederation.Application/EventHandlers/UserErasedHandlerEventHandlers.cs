using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Protocol.WsFederation.Application.Abstractions;

namespace Nexid.Protocol.WsFederation.Application.EventHandlers;

public sealed class UserErasedHandlerEventHandlers(IWsFedDbContextAbstractions db) : EventHandlerMessaging<UserErasedEvents>
{
    protected override async Task HandleAsync(UserErasedEvents e, CancellationToken ct)
    {
        db.Participations.RemoveRange(await db.Participations.IgnoreQueryFilters().Where(p => p.UserId == e.UserId).ToListAsync(ct));
        await db.SaveChangesAsync(ct);
    }
}
