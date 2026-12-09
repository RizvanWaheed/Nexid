namespace Nexid.Auth.Otp.Application.Options;

/// <summary>
/// One-time codes, magic links and push approval (section <c>Nexid:Otp</c>). Organisations choose which methods they use
/// (Admin → Settings → Sign-in methods); this section configures how codes are made and how they are delivered.
/// </summary>
public sealed class OtpSettingsOptions
{
    public const string Section = "Nexid:Otp";

    /// <summary>Digits in a code (6–10).</summary>
    public int CodeLength { get; set; } = 6;
    /// <summary>How long an e-mail or SMS code is valid.</summary>
    public TimeSpan CodeLifetime { get; set; } = TimeSpan.FromMinutes(5);
    /// <summary>Wrong codes accepted before a challenge is closed.</summary>
    public int MaxAttempts { get; set; } = 5;
    /// <summary>Minimum wait before another code is sent to the same user for the same purpose.</summary>
    public TimeSpan ResendAfter { get; set; } = TimeSpan.FromSeconds(30);
    /// <summary>Codes and links sent to one user (or one phone number) per hour.</summary>
    public int MaxSendsPerHour { get; set; } = 10;
    /// <summary>How long a magic link is valid.</summary>
    public TimeSpan MagicLinkLifetime { get; set; } = TimeSpan.FromMinutes(15);

    public SmsSettingsOptions Sms { get; set; } = new();
    public PushSettingsOptions Push { get; set; } = new();
}
