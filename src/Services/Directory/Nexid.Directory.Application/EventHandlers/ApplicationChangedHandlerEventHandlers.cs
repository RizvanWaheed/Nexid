using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Domain;

namespace Nexid.Directory.Application.EventHandlers;

public sealed class ApplicationChangedHandlerEventHandlers(IDirectoryDbContextAbstractions db) : EventHandlerMessaging<ApplicationChangedEvents>
{
    protected override async Task HandleAsync(ApplicationChangedEvents e, CancellationToken ct)
    {
        if (e.TenantId is not Guid tenantId) return;
        var app = await db.Applications.IgnoreQueryFilters().FirstOrDefaultAsync(a => a.Id == e.ApplicationId, ct);
        if (app is null)
        {
            app = new ApplicationRef { Id = e.ApplicationId, TenantId = tenantId, DisplayName = e.DisplayName };
            db.Applications.Add(app);
        }
        app.DisplayName = e.DisplayName;
        app.OwnerUserId = e.OwnerUserId;
        app.Enabled = e.Enabled;
        await db.SaveChangesAsync(ct);
    }
}
