using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Governance.Domain;

/// <summary>Self-service request for an application role or a group. Target facts are snapshotted from the Directory catalog.</summary>
public sealed class AccessRequest : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid RequesterId { get; set; }
    public Guid BeneficiaryId { get; set; }
    public Guid? AppRoleId { get; set; }
    public Guid? GroupId { get; set; }
    public required string TargetLabel { get; set; }
    public bool Privileged { get; set; }
    /// <summary>Application or group owner at submission time (re-checked against the Directory when deciding).</summary>
    public Guid? ApproverUserId { get; set; }
    public required string Justification { get; set; }
    public int? DurationDays { get; set; }
    public AccessRequestStatusDomain Status { get; set; } = AccessRequestStatusDomain.Pending;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid? DecidedBy { get; set; }
    public DateTimeOffset? DecidedAt { get; set; }
    public string? DecisionComment { get; set; }
}
