using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Otp.Domain;

/// <summary>
/// One code or link sent to the user. Only hashes are stored. A challenge for an unknown account is created too (and never
/// delivered), so the answer and the timing of "send me a code" do not reveal which accounts exist.
/// </summary>
public sealed class OtpChallenge : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid? UserId { get; set; }
    /// <summary>The pending sign-in this second factor completes (MFA only).</summary>
    public Guid? PendingId { get; set; }
    public OtpChannel Channel { get; set; }
    public OtpPurpose Purpose { get; set; }
    public string? CodeHash { get; set; }
    public string? LinkTokenHash { get; set; }
    /// <summary>Hash of the browser-held flow secret a magic link must be redeemed with (same-browser links).</summary>
    public string? BrowserBindingHash { get; set; }
    /// <summary>Phone number being confirmed (enrollment), encrypted.</summary>
    public string? DestinationProtected { get; set; }
    /// <summary>Relative URL the user continues to after a magic link.</summary>
    public string? ReturnUrl { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset? ConsumedAt { get; set; }

    public bool IsOpen(DateTimeOffset now) => ConsumedAt is null && ExpiresAt > now;
}
