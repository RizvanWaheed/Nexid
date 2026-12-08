using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Clients;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Domain;

namespace Nexid.Bio.Services;

/// <summary>
/// Resolves a subject from this service's replica. On a miss it asks the subject registry (bio-subjects) and seeds the
/// replica, so a modality added later needs no replay of old events.
/// </summary>
public sealed class SubjectDirectoryService(IBiometricDbContextAbstractions db, IInternalJsonClientClientContracts registry, TimeProvider time)
{
    public async Task<SubjectReplica> GetRequiredAsync(Guid subjectId, CancellationToken ct)
    {
        var replica = db.SubjectReplicas.Local.FirstOrDefault(s => s.SubjectId == subjectId)
                      ?? await db.SubjectReplicas.FirstOrDefaultAsync(s => s.SubjectId == subjectId, ct);
        if (replica is not null)
        {
            return replica.IsDeleted
                ? throw new BiometricNotFoundExceptionDomain(ReasonCodesDomain.SubjectNotFound, $"Subject '{subjectId}' was not found.")
                : replica;
        }

        var subject = await registry.GetAsync(ModalityRoutesDomain.SubjectsService, $"internal/biometrics/subjects/{subjectId}", ct)
                      ?? throw new BiometricNotFoundExceptionDomain(ReasonCodesDomain.SubjectNotFound, $"Subject '{subjectId}' was not found.");
        var json = subject;
        Guid? userId = json.TryGetProperty("userId", out var u) && u.ValueKind == System.Text.Json.JsonValueKind.String ? u.GetGuid() : null;
        var status = Enum.TryParse<BiometricSubjectStatusDomain>(json.GetProperty("status").GetString(), out var s) ? s : BiometricSubjectStatusDomain.Active;
        var version = json.TryGetProperty("updatedAt", out var v) ? v.GetDateTimeOffset() : time.GetUtcNow();
        replica = SubjectReplica.Create(subjectId, json.GetProperty("externalId").GetString(), userId, status, version);
        db.SubjectReplicas.Add(replica);
        return replica;
    }
}
