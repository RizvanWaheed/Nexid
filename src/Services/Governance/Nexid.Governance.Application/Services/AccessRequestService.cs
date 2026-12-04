using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.SharedKernel;
using Nexid.Governance.Application.Abstractions;
using Nexid.Governance.Domain;
using Nexid.Common.SharedKernel;

namespace Nexid.Governance.Application.Services;

/// <summary>Self-service access requests with owner/admin approval and time-bound grants (granted in the Directory).</summary>
public sealed class AccessRequestService(IGovernanceDbContextAbstractions db, IDirectoryClientClientContracts directory, IAuditPublisherAuditing audit, TimeProvider time)
{
    public async Task<AccessRequest> SubmitAsync(Guid requesterId, Guid? appRoleId, Guid? groupId, string justification, int? durationDays, CancellationToken ct = default)
    {
        if ((appRoleId is null) == (groupId is null)) throw new DomainValidationExceptionDomain("Request exactly one application role or one group.");
        if (string.IsNullOrWhiteSpace(justification) || justification.Trim().Length < 10)
            throw new DomainValidationExceptionDomain("Provide a business justification (at least 10 characters).");
        if (justification.Length > 2000) throw new DomainValidationExceptionDomain("The justification is limited to 2000 characters.");

        var item = await LoadTargetAsync(appRoleId, groupId, ct);
        if (!item.Requestable) throw new ForbiddenExceptionDomain("This entitlement cannot be requested.");
        if (item.MaxDurationDays is int max && (durationDays is null || durationDays > max)) durationDays = max;

        if (await db.AccessRequests.AnyAsync(r => r.BeneficiaryId == requesterId && r.Status == AccessRequestStatusDomain.Pending
                                                  && r.AppRoleId == appRoleId && r.GroupId == groupId, ct))
            throw new ConflictExceptionDomain("An identical request is already pending.");

        var request = new AccessRequest
        {
            RequesterId = requesterId,
            BeneficiaryId = requesterId,
            AppRoleId = appRoleId,
            GroupId = groupId,
            TargetLabel = Label(item),
            Privileged = item.Privileged,
            ApproverUserId = item.OwnerUserId,
            Justification = justification.Trim(),
            DurationDays = durationDays is > 0 ? durationDays : null,
            CreatedAt = time.GetUtcNow(),
        };
        db.AccessRequests.Add(request);
        audit.Enqueue(new AuditEntryAuditing("governance.access_request.submitted")
        {
            TargetType = "access_request", TargetId = request.Id.ToString(), Data = new { appRoleId, groupId, durationDays = request.DurationDays },
        });
        await db.SaveChangesAsync(ct);
        return request;
    }

    /// <summary>App owners approve requests for their app's roles; group owners for their groups; tenant admins for everything.</summary>
    public async Task<bool> CanDecideAsync(AccessRequest request, Guid deciderId, bool isTenantAdmin, CancellationToken ct = default)
    {
        if (request.BeneficiaryId == deciderId) return false; // no self-approval (segregation of duties)
        if (isTenantAdmin) return true;
        var current = await directory.GetCatalogItemAsync(request.AppRoleId is not null ? "app_role" : "group", request.AppRoleId ?? request.GroupId!.Value, ct);
        return current?.OwnerUserId == deciderId;
    }

    public async Task DecideAsync(Guid requestId, Guid deciderId, bool isTenantAdmin, bool approve, string? comment, CancellationToken ct = default)
    {
        var request = await db.AccessRequests.FirstOrDefaultAsync(r => r.Id == requestId, ct) ?? throw new NotFoundExceptionDomain("Access request");
        if (request.Status != AccessRequestStatusDomain.Pending) throw new ConflictExceptionDomain("The request has already been decided.");
        if (!await CanDecideAsync(request, deciderId, isTenantAdmin, ct)) throw new ForbiddenExceptionDomain("You are not an approver for this request.");

        var now = time.GetUtcNow();
        DateTimeOffset? expires = request.DurationDays is int d ? now.AddDays(d) : null;
        if (approve)
        {
            // Grant first: if the Directory refuses (user left, role deleted) the request stays pending and the error surfaces.
            await directory.GrantAsync(new GrantEntitlementRequestContracts(request.BeneficiaryId, request.AppRoleId, request.GroupId, expires,
                AssignmentSourceDomain.AccessRequest, request.Id, deciderId), ct);
        }

        request.Status = approve ? AccessRequestStatusDomain.Approved : AccessRequestStatusDomain.Rejected;
        request.DecidedBy = deciderId;
        request.DecidedAt = now;
        request.DecisionComment = comment;
        audit.Enqueue(new AuditEntryAuditing(approve ? "governance.access_request.approved" : "governance.access_request.rejected")
        {
            TargetType = "access_request", TargetId = request.Id.ToString(),
            Data = new { beneficiary = request.BeneficiaryId, request.AppRoleId, request.GroupId, expires, comment, request.Privileged },
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task CancelAsync(Guid requestId, Guid userId, CancellationToken ct = default)
    {
        var request = await db.AccessRequests.FirstOrDefaultAsync(r => r.Id == requestId && r.RequesterId == userId, ct) ?? throw new NotFoundExceptionDomain("Access request");
        if (request.Status != AccessRequestStatusDomain.Pending) throw new ConflictExceptionDomain("Only pending requests can be cancelled.");
        request.Status = AccessRequestStatusDomain.Cancelled;
        audit.Enqueue(new AuditEntryAuditing("governance.access_request.cancelled") { TargetType = "access_request", TargetId = request.Id.ToString() });
        await db.SaveChangesAsync(ct);
    }

    private async Task<CatalogItemDtoContracts> LoadTargetAsync(Guid? appRoleId, Guid? groupId, CancellationToken ct) =>
        appRoleId is Guid rid
            ? await directory.GetCatalogItemAsync("app_role", rid, ct) ?? throw new NotFoundExceptionDomain("Application role")
            : await directory.GetCatalogItemAsync("group", groupId!.Value, ct) ?? throw new NotFoundExceptionDomain("Group");

    private static string Label(CatalogItemDtoContracts item) => item.ApplicationName is { } app ? $"{app} / {item.Name}" : item.Name;
}
