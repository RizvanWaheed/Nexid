namespace Nexid.Auth.Otp.Application.Options;

/// <summary>Firebase Cloud Messaging HTTP v1 (<c>Nexid:Otp:Push:Fcm</c>).</summary>
public sealed class FcmSettingsOptions
{
    public string? ProjectId { get; set; }
    /// <summary>The service-account key JSON, or a path to the file.</summary>
    public string? ServiceAccount { get; set; }
}
