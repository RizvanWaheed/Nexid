using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Privacy.Application.Abstractions;
using Nexid.Privacy.Domain;
using Nexid.Common.SharedKernel;

namespace Nexid.Privacy.Application.Services;

/// <summary>
/// Data-subject rights (LGPD art. 18): access/portability export, rectification tracking and erasure. Erasure is a choreography:
/// UserErasureRequested → Directory pseudonymises → UserErased → every service deletes its personal data; this service then
/// completes the request. Audit events are retained under LGPD art. 16 and reference the subject only by its opaque id.
/// </summary>
public sealed class DsarService(IPrivacyDbContextAbstractions db, PersonalDataExporterServices exporter, IDirectoryClientClientContracts directory, IEventPublisherMessaging events, IAuditPublisherAuditing audit,
    TimeProvider time)
{
    public async Task<DataSubjectRequest> SubmitAsync(Guid? userId, string subjectEmail, DsarTypeDomain type, string? details, string channel, CancellationToken ct = default)
    {
        if (details is { Length: > 4000 }) throw new DomainValidationExceptionDomain("Details are limited to 4000 characters.");
        var now = time.GetUtcNow();
        var request = new DataSubjectRequest
        {
            UserId = userId, SubjectEmail = subjectEmail, Type = type, Details = details, Channel = channel, ReceivedAt = now,
            DueAt = now.AddDays(DataSubjectRequest.StatutoryResponseDays),
        };
        db.Requests.Add(request);
        audit.Enqueue(new AuditEntryAuditing("privacy.dsar.received")
        {
            TargetType = "dsar", TargetId = request.Id.ToString(), Data = new { type = type.ToString(), channel, subject = userId },
        });
        await db.SaveChangesAsync(ct);
        return request;
    }

    public async Task StartAsync(Guid requestId, Guid handledBy, CancellationToken ct = default)
    {
        var r = await db.Requests.FirstOrDefaultAsync(x => x.Id == requestId, ct) ?? throw new NotFoundExceptionDomain("Request");
        if (r.Status != DsarStatusDomain.Received) throw new ConflictExceptionDomain("Only new requests can be started.");
        r.Status = DsarStatusDomain.InProgress;
        r.HandledBy = handledBy;
        audit.Enqueue(new AuditEntryAuditing("privacy.dsar.started") { TargetType = "dsar", TargetId = requestId.ToString() });
        await db.SaveChangesAsync(ct);
    }

    public async Task<DataSubjectRequest> FulfilAccessAsync(Guid requestId, Guid handledBy, CancellationToken ct = default)
    {
        var request = await LoadOpenAsync(requestId, ct);
        if (request.UserId is not Guid userId) throw new DomainValidationExceptionDomain("The request is not linked to an identity.");
        request.ExportJson = await exporter.BuildAsync(userId, ct);
        Complete(request, handledBy, "Export generated.");
        await db.SaveChangesAsync(ct);
        return request;
    }

    /// <summary>Dispatches erasure; the request completes when the UserErased event comes back.</summary>
    public async Task<DataSubjectRequest> RequestErasureAsync(Guid requestId, Guid handledBy, CancellationToken ct = default)
    {
        var request = await LoadOpenAsync(requestId, ct);
        if (request.Type != DsarTypeDomain.Erasure) throw new ConflictExceptionDomain("Only erasure requests can trigger erasure.");
        if (request.UserId is not Guid userId) throw new DomainValidationExceptionDomain("The request is not linked to an identity.");
        if (userId == handledBy) throw new ForbiddenExceptionDomain("Another administrator must process your own erasure.");
        if (request.ErasureRequestedAt is not null) throw new ConflictExceptionDomain("Erasure is already in progress.");

        var user = await directory.GetUserAsync(userId, ct) ?? throw new NotFoundExceptionDomain("User");
        if (user.AdminRole == AdminRoleDomain.TenantAdmin) throw new ConflictExceptionDomain("Remove the administrator role (and assign another administrator) before erasure.");

        request.Status = DsarStatusDomain.InProgress;
        request.HandledBy = handledBy;
        request.ErasureRequestedAt = time.GetUtcNow();
        events.Enqueue(new UserErasureRequestedEvents(userId, request.Id));
        audit.Enqueue(new AuditEntryAuditing("privacy.dsar.erasure_requested") { TargetType = "dsar", TargetId = request.Id.ToString(), Data = new { subject = userId } });
        await db.SaveChangesAsync(ct);
        return request;
    }

    public async Task RejectAsync(Guid requestId, Guid handledBy, string reason, CancellationToken ct = default)
    {
        var request = await LoadOpenAsync(requestId, ct);
        request.Status = DsarStatusDomain.Rejected;
        request.HandledBy = handledBy;
        request.CompletedAt = time.GetUtcNow();
        request.ResolutionNotes = reason;
        audit.Enqueue(new AuditEntryAuditing("privacy.dsar.rejected") { TargetType = "dsar", TargetId = request.Id.ToString(), Data = new { reason } });
        await db.SaveChangesAsync(ct);
    }

    public async Task<DataSubjectRequest> CompleteManuallyAsync(Guid requestId, Guid handledBy, string notes, CancellationToken ct = default)
    {
        var request = await LoadOpenAsync(requestId, ct);
        Complete(request, handledBy, notes);
        await db.SaveChangesAsync(ct);
        return request;
    }

    public void Complete(DataSubjectRequest request, Guid? handledBy, string notes)
    {
        request.Status = DsarStatusDomain.Completed;
        request.HandledBy = handledBy ?? request.HandledBy;
        request.CompletedAt = time.GetUtcNow();
        request.ResolutionNotes = notes;
        audit.Enqueue(new AuditEntryAuditing("privacy.dsar.completed")
        {
            TenantId = request.TenantId, TargetType = "dsar", TargetId = request.Id.ToString(),
            Data = new { type = request.Type.ToString(), onTime = request.CompletedAt <= request.DueAt },
        });
    }

    private async Task<DataSubjectRequest> LoadOpenAsync(Guid id, CancellationToken ct)
    {
        var request = await db.Requests.FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw new NotFoundExceptionDomain("Data subject request");
        if (request.Status is DsarStatusDomain.Completed or DsarStatusDomain.Rejected) throw new ConflictExceptionDomain("The request is already closed.");
        return request;
    }
}
