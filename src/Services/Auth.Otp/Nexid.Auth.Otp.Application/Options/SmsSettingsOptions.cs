namespace Nexid.Auth.Otp.Application.Options;

/// <summary>SMS delivery (<c>Nexid:Otp:Sms</c>).</summary>
public sealed class SmsSettingsOptions
{
    /// <summary>
    /// <c>None</c> (SMS off), <c>Twilio</c>, <c>Webhook</c> (signed JSON POST to your gateway), <c>Http</c> (any HTTP SMS API,
    /// e.g. a national bulk-SMS gateway, from a URL/body template) or <c>Log</c> (development only: the text is logged).
    /// </summary>
    public string Provider { get; set; } = "None";
    /// <summary>Sender name shown in the SMS where the provider supports alphanumeric senders.</summary>
    public string? SenderId { get; set; }
    public TwilioSettingsOptions Twilio { get; set; } = new();
    public SmsWebhookSettingsOptions Webhook { get; set; } = new();
    public SmsHttpSettingsOptions Http { get; set; } = new();

    public bool Enabled => !string.Equals(Provider, "None", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(Provider);
}
