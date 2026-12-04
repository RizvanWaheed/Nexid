using Nexid.Auth.SharedKernel;

namespace Nexid.Audit.Application.Contracts;

public sealed record AuditRowContracts(long Sequence, DateTimeOffset Timestamp, string Service, string EventType, AuditOutcomeDomain Outcome, string? ActorType, string? ActorId,
    string? ActorDisplay, string? TargetType, string? TargetId, string? IpAddress, string? Data, string Hash);
