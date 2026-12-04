namespace Nexid.Auth.Messaging;

/// <summary>Position of a consuming service in the event log (bus.consumer_offsets).</summary>
public sealed class ConsumerOffsetMessaging
{
    public required string Consumer { get; set; }
    public long LastSequence { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
