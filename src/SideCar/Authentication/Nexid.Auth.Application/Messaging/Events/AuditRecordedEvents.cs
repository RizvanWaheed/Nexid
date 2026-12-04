using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Messaging.Events;

/// <summary>Security-relevant fact reported by any service; the Audit service appends it to the hash chain.</summary>
public sealed record AuditRecordedEvents(
    string Service,
    string EventType,
    AuditOutcomeDomain Outcome,
    string? ActorType,
    string? ActorId,
    string? ActorDisplay,
    string? TargetType,
    string? TargetId,
    string? IpAddress,
    string? UserAgent,
    string? CorrelationId,
    string? SessionId,
    string? Data) : IntegrationEventMessaging;
