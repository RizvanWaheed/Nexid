namespace Nexid.Audit.Application.Options;

/// <summary>Retention of operational data (Nexid:Retention). The audit chain itself is never pruned.</summary>
public sealed class RetentionOptions
{
    public const string Section = "Nexid:Retention";

    /// <summary>Delivered/abandoned webhook delivery rows.</summary>
    public int WebhookDeliveryDays { get; set; } = 30;
    /// <summary>bus.events rows. A consumer offline longer than this misses events; size it above your longest outage.</summary>
    public int BusEventDays { get; set; } = 14;
    public int DeadLetterDays { get; set; } = 90;
}
