namespace Nexid.Auth.Otp.Application.Abstractions;

/// <summary>Sends one SMS (implemented per <c>Nexid:Otp:Sms:Provider</c>).</summary>
public interface ISmsSenderAbstractions
{
    bool Enabled { get; }
    Task SendAsync(string toE164, string text, string tenantSlug, CancellationToken ct);
}
