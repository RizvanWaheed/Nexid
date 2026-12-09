namespace Nexid.Auth.Otp.Application.Options;

/// <summary>Push approval (<c>Nexid:Otp:Push</c>).</summary>
public sealed class PushSettingsOptions
{
    /// <summary>
    /// How phones are woken up: <c>None</c> (push off), <c>Polling</c> (no notification; the app polls), <c>Webhook</c> (signed
    /// JSON POST to your notification service), <c>Fcm</c> (Firebase Cloud Messaging HTTP v1) or <c>Apns</c> (Apple).
    /// </summary>
    public string Provider { get; set; } = "None";
    /// <summary>How long a sign-in waits for approval.</summary>
    public TimeSpan ApprovalLifetime { get; set; } = TimeSpan.FromMinutes(2);
    /// <summary>How long a device-registration code (QR) is valid.</summary>
    public TimeSpan ActivationLifetime { get; set; } = TimeSpan.FromMinutes(10);
    /// <summary>Accepted clock difference for signed device requests.</summary>
    public TimeSpan ClockSkew { get; set; } = TimeSpan.FromMinutes(5);
    public PushWebhookSettingsOptions Webhook { get; set; } = new();
    public FcmSettingsOptions Fcm { get; set; } = new();
    public ApnsSettingsOptions Apns { get; set; } = new();

    public bool Enabled => !string.Equals(Provider, "None", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(Provider);
}
