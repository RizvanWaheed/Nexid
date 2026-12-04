using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Governance.Application.Abstractions;

namespace Nexid.Governance.Application.EventHandlers;

/// <summary>Removes the subject's requests and review items (justifications and comments are personal data).</summary>
public sealed class UserErasedHandlerEventHandlers(IGovernanceDbContextAbstractions db) : EventHandlerMessaging<UserErasedEvents>
{
    protected override async Task HandleAsync(UserErasedEvents e, CancellationToken ct)
    {
        await db.AccessRequests.IgnoreQueryFilters().Where(r => r.BeneficiaryId == e.UserId || r.RequesterId == e.UserId).ExecuteDeleteAsync(ct);
        await db.ReviewItems.IgnoreQueryFilters().Where(i => i.UserId == e.UserId).ExecuteDeleteAsync(ct);
    }
}
