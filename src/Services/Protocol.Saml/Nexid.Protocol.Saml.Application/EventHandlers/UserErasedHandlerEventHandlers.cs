using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Protocol.Saml.Application.Abstractions;

namespace Nexid.Protocol.Saml.Application.EventHandlers;

public sealed class UserErasedHandlerEventHandlers(ISamlDbContextAbstractions db) : EventHandlerMessaging<UserErasedEvents>
{
    protected override async Task HandleAsync(UserErasedEvents e, CancellationToken ct)
    {
        db.Links.RemoveRange(await db.Links.IgnoreQueryFilters().Where(l => l.UserId == e.UserId).ToListAsync(ct));
        db.Participations.RemoveRange(await db.Participations.IgnoreQueryFilters().Where(p => p.UserId == e.UserId).ToListAsync(ct));
        await db.SaveChangesAsync(ct);
    }
}
