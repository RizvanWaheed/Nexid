namespace Nexid.Auth.Messaging;

/// <summary>Base for events exchanged between services through the transactional outbox (bus.events).</summary>
public abstract record IntegrationEventMessaging
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;
    public Guid? TenantId { get; init; }
}
