using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Audit.Domain;

public sealed class WebhookDelivery : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid SubscriptionId { get; set; }
    public WebhookSubscription? Subscription { get; set; }
    public long AuditEventId { get; set; }
    public AuditEvent? AuditEvent { get; set; }
    public DeliveryStatusDomain Status { get; set; } = DeliveryStatusDomain.Pending;
    public int Attempts { get; set; }
    public DateTimeOffset NextAttemptAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? LockedUntil { get; set; }
    public int? LastStatusCode { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset? DeliveredAt { get; set; }
}
