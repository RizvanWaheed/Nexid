using Microsoft.EntityFrameworkCore;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Privacy.Application.Abstractions;
using Nexid.Privacy.Application.Services;

namespace Nexid.Privacy.Application.EventHandlers;

/// <summary>Completes the originating DSAR and strips the subject's contact data from every request kept as evidence.</summary>
public sealed class UserErasedHandlerEventHandlers(IPrivacyDbContextAbstractions db, DsarService dsar) : EventHandlerMessaging<UserErasedEvents>
{
    protected override async Task HandleAsync(UserErasedEvents e, CancellationToken ct)
    {
        var requests = await db.Requests.IgnoreQueryFilters().Where(r => r.UserId == e.UserId).ToListAsync(ct);
        foreach (var r in requests)
        {
            r.SubjectEmail = "erased";
            r.Details = null;
            r.ExportJson = null;
            if (r.Id == e.RequestId && r.Status is DsarStatusDomain.Received or DsarStatusDomain.InProgress)
                dsar.Complete(r, null, "Personal data erased in every service; audit trail retained under LGPD art. 16.");
        }
        // Consent records identify the person (who agreed to what, from where): erased with the account.
        await db.Records.IgnoreQueryFilters().Where(r => r.UserId == e.UserId).ExecuteDeleteAsync(ct);
        await db.SaveChangesAsync(ct);
    }
}
