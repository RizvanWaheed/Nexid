namespace Nexid.Auth.Messaging;

/// <summary>
/// Row of the shared event log (bus.events). Producers insert it in their business transaction with
/// <see cref="Sequence"/> = null; the sequencer numbers committed rows in commit order, and consumers read by sequence.
/// </summary>
public sealed class EventEnvelopeMessaging
{
    public long Id { get; set; }

    /// <summary>Position in the global, gap-free commit order; null until the sequencer has seen the committed row.</summary>
    public long? Sequence { get; set; }

    public required string Type { get; set; }
    public Guid? TenantId { get; set; }
    public required string Payload { get; set; }
    public required string Producer { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
}
