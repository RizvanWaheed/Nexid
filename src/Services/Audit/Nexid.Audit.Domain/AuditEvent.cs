using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Audit.Domain;

/// <summary>
/// Append-only audit record. Each tenant has an independent hash chain:
/// Hash = SHA-256(canonical(event) || PreviousHash). UPDATE/DELETE/TRUNCATE are blocked by a database trigger.
/// </summary>
public sealed class AuditEvent : ITenantOwnedDomain
{
    public long Id { get; set; }
    public Guid TenantId { get; set; }
    public long Sequence { get; set; }
    public DateTimeOffset Timestamp { get; set; }
    /// <summary>Id of the AuditRecorded integration event: makes at-least-once delivery idempotent.</summary>
    public Guid SourceEventId { get; set; }
    public required string Service { get; set; }
    public required string EventType { get; set; }
    public AuditOutcomeDomain Outcome { get; set; }
    public string? ActorType { get; set; }
    public string? ActorId { get; set; }
    public string? ActorDisplay { get; set; }
    public string? TargetType { get; set; }
    public string? TargetId { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? CorrelationId { get; set; }
    public string? SessionId { get; set; }
    /// <summary>JSON payload stored as text (not jsonb) so the hashed bytes round-trip exactly.</summary>
    public string? Data { get; set; }
    public required string PreviousHash { get; set; }
    public string Hash { get; set; } = string.Empty;
}
