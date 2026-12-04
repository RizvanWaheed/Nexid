using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Federation.Application.Abstractions;

namespace Nexid.Auth.Federation.Application.EventHandlers;

public sealed class UserErasedHandlerEventHandlers(IFederationDbContextAbstractions db) : EventHandlerMessaging<UserErasedEvents>
{
    protected override Task HandleAsync(UserErasedEvents e, CancellationToken ct) =>
        db.Logins.IgnoreQueryFilters().Where(l => l.UserId == e.UserId).ExecuteDeleteAsync(ct);
}
