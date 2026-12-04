using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Session.Application.Abstractions;

namespace Nexid.Session.Application.EventHandlers;

public sealed class FactorRemovedHandlerEventHandlers(ISessionDbContextAbstractions db) : EventHandlerMessaging<FactorRemovedEvents>
{
    protected override Task HandleAsync(FactorRemovedEvents e, CancellationToken ct) =>
        db.UserFactors.IgnoreQueryFilters().Where(f => f.UserId == e.UserId && f.Method == e.Method).ExecuteDeleteAsync(ct);
}
