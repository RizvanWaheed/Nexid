using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Auditing;

public sealed record AuditEntryAuditing(string EventType, AuditOutcomeDomain Outcome = AuditOutcomeDomain.Success)
{
    public Guid? TenantId { get; init; }
    public string? ActorType { get; init; }
    public string? ActorId { get; init; }
    public string? ActorDisplay { get; init; }
    public string? TargetType { get; init; }
    public string? TargetId { get; init; }
    public object? Data { get; init; }
}
