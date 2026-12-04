namespace Nexid.Auth.Messaging;

/// <summary>An event a consumer gave up on after its retries (bus.dead_letters).</summary>
public sealed class DeadLetterMessaging
{
    public long Id { get; set; }
    public required string Consumer { get; set; }
    public long EventId { get; set; }
    public required string Type { get; set; }
    public required string Error { get; set; }
    public DateTimeOffset FailedAt { get; set; }
}
