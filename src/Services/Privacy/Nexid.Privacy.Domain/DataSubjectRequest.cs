using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Privacy.Domain;

/// <summary>Data-subject rights request (LGPD art. 18).</summary>
public sealed class DataSubjectRequest : ITenantOwnedDomain
{
    /// <summary>LGPD art. 19 II: full statement within 15 days of the request.</summary>
    public const int StatutoryResponseDays = 15;

    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid? UserId { get; set; }
    public required string SubjectEmail { get; set; }
    public DsarTypeDomain Type { get; set; }
    public DsarStatusDomain Status { get; set; } = DsarStatusDomain.Received;
    public string? Details { get; set; }
    public string Channel { get; set; } = "self-service";
    public DateTimeOffset ReceivedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset DueAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public Guid? HandledBy { get; set; }
    public string? ResolutionNotes { get; set; }
    /// <summary>Machine-readable export generated for access/portability requests.</summary>
    public string? ExportJson { get; set; }
    /// <summary>Set when erasure was dispatched; completion arrives with the UserErased event.</summary>
    public DateTimeOffset? ErasureRequestedAt { get; set; }
}
