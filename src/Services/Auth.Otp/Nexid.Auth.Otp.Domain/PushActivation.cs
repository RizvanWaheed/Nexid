using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Otp.Domain;

/// <summary>A short-lived, single-use code the signed-in user shows (as a QR code) to register a phone.</summary>
public sealed class PushActivation : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public required string CodeHash { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? ConsumedAt { get; set; }
}
