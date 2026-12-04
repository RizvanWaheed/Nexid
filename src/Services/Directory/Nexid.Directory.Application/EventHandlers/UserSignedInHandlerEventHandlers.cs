using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Directory.Application.Abstractions;

namespace Nexid.Directory.Application.EventHandlers;

public sealed class UserSignedInHandlerEventHandlers(IDirectoryDbContextAbstractions db) : EventHandlerMessaging<UserSignedInEvents>
{
    protected override Task HandleAsync(UserSignedInEvents e, CancellationToken ct) =>
        db.Users.IgnoreQueryFilters().Where(u => u.Id == e.UserId && (u.LastLoginAt == null || u.LastLoginAt < e.OccurredAt))
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.LastLoginAt, e.OccurredAt), ct);
}
