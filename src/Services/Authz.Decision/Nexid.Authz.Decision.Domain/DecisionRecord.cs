using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Decision.Domain;

/// <summary>One logged decision (audit trail of the policy decision point).</summary>
public sealed class DecisionRecord : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public DateTimeOffset At { get; set; }
    public required string Subject { get; set; }
    public required string Action { get; set; }
    public required string Resource { get; set; }
    public bool Allowed { get; set; }
    public Effect Effect { get; set; }
    public required string Binding { get; set; }

    /// <summary>Per-engine outcomes, e.g. <c>rbac=permit(role:editor); rebac=not_applicable</c>.</summary>
    public required string Engines { get; set; }

    public required string Caller { get; set; }
    public double DurationMs { get; set; }
    public bool Cached { get; set; }
    public string? TraceId { get; set; }
}
