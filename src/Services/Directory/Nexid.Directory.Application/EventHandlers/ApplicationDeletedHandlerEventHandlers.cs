using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Directory.Application.Abstractions;

namespace Nexid.Directory.Application.EventHandlers;

public sealed class ApplicationDeletedHandlerEventHandlers(IDirectoryDbContextAbstractions db) : EventHandlerMessaging<ApplicationDeletedEvents>
{
    protected override async Task HandleAsync(ApplicationDeletedEvents e, CancellationToken ct)
    {
        await db.AppRoles.IgnoreQueryFilters().Where(r => r.ApplicationId == e.ApplicationId).ExecuteDeleteAsync(ct);
        await db.Applications.IgnoreQueryFilters().Where(a => a.Id == e.ApplicationId).ExecuteDeleteAsync(ct);
    }
}
