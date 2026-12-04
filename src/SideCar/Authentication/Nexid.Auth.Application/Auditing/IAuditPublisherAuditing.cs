namespace Nexid.Auth.Auditing;

public interface IAuditPublisherAuditing
{
    /// <summary>Queues the audit fact in the outbox; it commits with the caller's SaveChanges.</summary>
    void Enqueue(AuditEntryAuditing entry);

    /// <summary>Queues and commits immediately.</summary>
    Task RecordAsync(AuditEntryAuditing entry, CancellationToken ct = default);
}
