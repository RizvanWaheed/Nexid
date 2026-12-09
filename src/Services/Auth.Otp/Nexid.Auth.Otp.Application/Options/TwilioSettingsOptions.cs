namespace Nexid.Auth.Otp.Application.Options;

/// <summary>Twilio Programmable Messaging (<c>Nexid:Otp:Sms:Twilio</c>).</summary>
public sealed class TwilioSettingsOptions
{
    public string? AccountSid { get; set; }
    public string? AuthToken { get; set; }
    /// <summary>Sender number in E.164; or set <see cref="MessagingServiceSid"/>.</summary>
    public string? From { get; set; }
    public string? MessagingServiceSid { get; set; }
}
