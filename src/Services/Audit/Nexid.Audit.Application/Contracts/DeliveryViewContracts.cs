using Nexid.Auth.SharedKernel;

namespace Nexid.Audit.Application.Contracts;

public sealed record DeliveryViewContracts(Guid Id, DeliveryStatusDomain Status, int Attempts, DateTimeOffset NextAttemptAt, DateTimeOffset? DeliveredAt, int? LastStatusCode,
    string? LastError, string EventType, long Sequence);
