using Nexid.Auth.Otp.Domain;

namespace Nexid.Auth.Otp.Application.Abstractions;

/// <summary>Wakes a registered phone up for a pending approval (implemented per <c>Nexid:Otp:Push:Provider</c>).</summary>
public interface IPushNotifierAbstractions
{
    bool Enabled { get; }
    /// <summary>Best effort: a failed notification is logged; the app still finds the challenge by polling.</summary>
    Task NotifyAsync(PushDevice device, string? pushToken, Guid challengeId, string tenantSlug, CancellationToken ct);
}
