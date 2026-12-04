using Microsoft.EntityFrameworkCore;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Governance.Application.Abstractions;

namespace Nexid.Governance.Application.EventHandlers;

/// <summary>Leavers' pending requests are cancelled so approvers do not grant access to departed users.</summary>
public sealed class UserStatusChangedHandlerEventHandlers(IGovernanceDbContextAbstractions db) : EventHandlerMessaging<UserStatusChangedEvents>
{
    protected override Task HandleAsync(UserStatusChangedEvents e, CancellationToken ct) =>
        e.Status != UserStatusDomain.Deprovisioned
            ? Task.CompletedTask
            : db.AccessRequests.IgnoreQueryFilters().Where(r => r.BeneficiaryId == e.UserId && r.Status == AccessRequestStatusDomain.Pending)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, AccessRequestStatusDomain.Cancelled).SetProperty(r => r.DecisionComment, "Beneficiary deprovisioned"), ct);
}
