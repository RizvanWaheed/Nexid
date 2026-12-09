namespace Nexid.Auth.Otp.Application.Options;

/// <summary>Apple Push Notification service, token-based (<c>Nexid:Otp:Push:Apns</c>).</summary>
public sealed class ApnsSettingsOptions
{
    public string? TeamId { get; set; }
    public string? KeyId { get; set; }
    /// <summary>The .p8 key (PEM), or a path to the file.</summary>
    public string? PrivateKey { get; set; }
    /// <summary>The app's bundle id (the APNs topic).</summary>
    public string? BundleId { get; set; }
    /// <summary>false: the sandbox environment.</summary>
    public bool Production { get; set; } = true;
}
