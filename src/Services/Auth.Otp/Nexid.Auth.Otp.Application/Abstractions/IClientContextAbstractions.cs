namespace Nexid.Auth.Otp.Application.Abstractions;

/// <summary>The caller's address and browser, shown on the phone with a push approval.</summary>
public interface IClientContextAbstractions
{
    string? IpAddress { get; }
    string? UserAgent { get; }
}
