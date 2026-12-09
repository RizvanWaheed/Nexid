using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Otp.Domain;

/// <summary>
/// An e-mail or SMS second factor the user turned on. For SMS the confirmed phone number is kept encrypted; e-mail codes
/// always go to the user's current confirmed address in the directory.
/// </summary>
public sealed class OtpFactor : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public OtpChannel Channel { get; set; }
    /// <summary>E.164 phone number, encrypted (SMS only).</summary>
    public string? DestinationProtected { get; set; }
    /// <summary>Masked phone number for display, e.g. <c>+92•••••••4567</c>.</summary>
    public string? DestinationHint { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? LastUsedAt { get; set; }
}
